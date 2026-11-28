using System.Net;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class AuthApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public AuthApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 正しいログイン情報で認証し、JWTを取得できる
     */
    [Fact]
    public async Task Authenticate_valid_credentials_returns_token()
    {
        await _database.ResetAsync();
        await SeedAuthDataAsync();
        using var client = _factory.CreateClient();
        var request = new LoginViewModel
        {
            UserName = "authuser",
            Password = "pass1234"
        };

        // AuthControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/Users/authenticate", request);

        // レスポンスを取得し、認証結果とJWTを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<LoginViewModel>();
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal("認証ユーザー", result.UserName);
        Assert.Equal("ROLE_WORKER", result.UserRole);
    }

    /**
     * 誤ったログイン情報では認証できない
     */
    [Theory]
    [MemberData(nameof(InvalidCredentialCases))]
    public async Task Authenticate_invalid_credentials_returns_bad_request(AuthApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedAuthDataAsync();
        using var client = _factory.CreateClient();
        var request = new LoginViewModel
        {
            UserName = testCase.UserName,
            Password = testCase.Password
        };

        // AuthControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/Users/authenticate", request);

        // 異常系テストを検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        if (testCase.ExpectedMessage is not null)
        {
            Assert.Contains(testCase.ExpectedMessage, await response.Content.ReadAsStringAsync());
        }
    }

    public static IEnumerable<object[]> InvalidCredentialCases =>
        AuthApiCases.InvalidCredentials.Select(testCase => new object[] { testCase });

    private async Task SeedAuthDataAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MRoles.Add(new MRole
        {
            Id = 1,
            Name = "ROLE_WORKER",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        db.MUsers.Add(new MUser
        {
            Id = 1,
            LoginId = "authuser",
            Name = "認証ユーザー",
            Password = "pass1234",
            RoleId = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    public void Dispose() => _factory.Dispose();
}
