using System.Net;
using System.Net.Http.Json;
using MeasurementSystemAPI.Models;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * 旧パスワード認証は廃止済み。410 Gone を検証する。
 */
[Collection(PostgreSqlCollection.Name)]
public sealed class AuthApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly ApiTestFactory _factory;

    public AuthApiTests(PostgreSqlFixture database)
    {
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * Users/authenticate はトークンを発行せず 410 を返す
     */
    [Fact]
    public async Task Authenticate_is_gone_and_does_not_return_token()
    {
        using var client = _factory.CreateClient();
        var request = new LoginViewModel
        {
            UserName = "authuser",
            Password = "pass1234"
        };

        using var response = await client.PostAsJsonAsync("/api/Users/authenticate", request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
    }

    /**
     * 入力内容に関わらずパスワード認証エンドポイントは 410
     */
    [Theory]
    [MemberData(nameof(GoneCases))]
    public async Task Authenticate_any_payload_returns_gone(AuthApiCase testCase)
    {
        using var client = _factory.CreateClient();
        var request = new LoginViewModel
        {
            UserName = testCase.UserName,
            Password = testCase.Password
        };

        using var response = await client.PostAsJsonAsync("/api/Users/authenticate", request);
        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    public static IEnumerable<object[]> GoneCases =>
        AuthApiCases.InvalidCredentials.Select(testCase => new object[] { testCase });

    public void Dispose() => _factory.Dispose();
}
