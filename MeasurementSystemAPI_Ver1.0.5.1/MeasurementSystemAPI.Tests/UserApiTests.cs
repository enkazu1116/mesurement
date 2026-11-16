using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class UserApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public UserApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 管理者は削除されていないユーザー一覧を取得できる
     */
    [Fact]
    public async Task GetUsers_admin_returns_active_users()
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());

        // UserControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MUsers/users");

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<List<UserDto>>();
        Assert.NotNull(users);
        Assert.Equal(new[] { "worker01", "manager01" }, users.Select(user => user.LoginId));
        Assert.DoesNotContain(users, user => user.LoginId == "deleted01");
    }

    /**
     * 管理者以外はユーザー一覧を取得できない
     */
    [Fact]
    public async Task GetUsers_worker_returns_bad_request()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // UserControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MUsers/users");

        // 異常系テストを検証
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("ユーザ情報を取得する権限がありません。", await response.Content.ReadAsStringAsync());
    }

    /**
     * 管理者は存在しないユーザーIDを取得できない
     */
    [Fact]
    public async Task GetUser_missing_id_returns_not_found()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());

        // UserControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MUsers/user?id=999");

        // 異常系テストを検証
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /**
     * 管理者は指定したユーザー情報を取得できる
     */
    [Fact]
    public async Task GetUser_admin_returns_user()
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());

        // UserControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MUsers/user?id=1");

        // レスポンスを取得し、ユーザー情報を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal("worker01", user.LoginId);
        Assert.Equal("ROLE_WORKER", user.Role);
    }

    /**
     * 作業者は指定したユーザー情報を取得できない
     */
    [Fact]
    public async Task GetUser_worker_returns_bad_request()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // UserControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MUsers/user?id=1");

        // 異常系テストを検証
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("ユーザ情報を取得する権限がありません。", await response.Content.ReadAsStringAsync());
    }

    /**
     * 未認証ではユーザーAPIを呼び出せない
     */
    [Theory]
    [InlineData("/api/MUsers/users")]
    [InlineData("/api/MUsers/user?id=1")]
    [InlineData("/api/MUsers/add-user")]
    public async Task UserEndpoints_without_authentication_return_unauthorized(string path)
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // UserControllerからAPIを呼び出し
        using var response = path.EndsWith("add-user")
            ? await client.PostAsJsonAsync(path, new CreateUserDto
            {
                LoginId = "unauthorized",
                Password = "pass1234",
                Name = "未認証"
            })
            : await client.GetAsync(path);

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * ユーザー追加ケースを使い、作成結果とDB登録内容を検証
     */
    [Theory]
    [MemberData(nameof(AddUserCases))]
    public async Task AddUser_uses_shared_cases_and_persists_user(CreateUserDto testCase)
    {
        await _database.ResetAsync();
        await SeedRolesAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());

        // UserControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/MUsers/add-user", testCase);

        // レスポンスを取得し、ステータスコードからテスト結果を検証
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected {HttpStatusCode.OK}, actual {response.StatusCode}: {body}");

        // DB情報をファクトリーから取得
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // 統合テスト用DBから登録されたユーザーを取得
        var user = await db.MUsers
            .AsNoTracking()
            .SingleAsync(row => row.LoginId == testCase.LoginId);
        Assert.Equal(testCase.Name, user.Name);
        Assert.False(user.DeleteFlag);
        Assert.Equal("integration-worker", user.InsertUser);
        Assert.Equal("integration-worker", user.UpdateUser);
    }

    /**
     * ログインID重複時はユーザーを追加しない
     */
    [Fact]
    public async Task AddUser_duplicate_login_id_returns_bad_request()
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());
        var request = new CreateUserDto
        {
            LoginId = "worker01",
            Password = "pass1234",
            Name = "重複ユーザー",
            Role = "作業者"
        };

        // UserControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/MUsers/add-user", request);

        // 異常系テストを検証
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(3, await CountUsersAsync());
    }

    public static IEnumerable<object[]> AddUserCases =>
        UserApiCases.AddUser.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient(string? token = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", token ?? TestJwt.ForWorker());
        return client;
    }

    private async Task SeedRolesAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var now = new DateTime(2026, 1, 1);
        db.MRoles.AddRange(
            new MRole
            {
                Id = 1,
                Name = "ROLE_WORKER",
                DeleteFlag = false,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            },
            new MRole
            {
                Id = 2,
                Name = "ROLE_MANAGER",
                DeleteFlag = false,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            });
        await db.SaveChangesAsync();
    }

    private async Task SeedUsersAsync()
    {
        await SeedRolesAsync();
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var now = new DateTime(2026, 1, 1);
        db.MUsers.AddRange(
            CreateUser(1, "worker01", "作業者", 1, false, now),
            CreateUser(2, "manager01", "管理者", 2, false, now),
            CreateUser(3, "deleted01", "削除済み", 1, true, now));
        await db.SaveChangesAsync();
    }

    private static MUser CreateUser(int id, string loginId, string name, int roleId, bool deleted, DateTime now)
    {
        return new MUser
        {
            Id = id,
            LoginId = loginId,
            Name = name,
            Password = "pass1234",
            RoleId = roleId,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
    }

    private async Task<int> CountUsersAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        return await db.MUsers.CountAsync();
    }

    public void Dispose() => _factory.Dispose();
}
