using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystem.Domain.Identity;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using MeasurementSystemAPI.Security.Passwords;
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
        var seededLoginIds = users
            .Where(user => user.LoginId is not (TestJwt.WorkerLoginId or TestJwt.AdminLoginId))
            .Select(user => user.LoginId);
        Assert.Equal(new[] { "worker01", "manager01" }, seededLoginIds);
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
    [MemberData(nameof(UnauthenticatedUserEndpointCases))]
    public async Task UserEndpoints_without_authentication_return_unauthorized(
        UnauthenticatedUserEndpointApiCase testCase)
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(
            new HttpMethod(testCase.Method), testCase.Path);
        if (testCase.HasBody)
        {
            request.Content = testCase.Id == "add-user"
                ? JsonContent.Create(new CreateUserDto
                {
                    LoginId = "unauth",
                    Password = "pass1234",
                    Name = "未認証"
                })
                : JsonContent.Create(new EditUserDto
                {
                    Id = 1,
                    LoginId = "unauth",
                    Name = "未認証",
                    Role = "ROLE_WORKER"
                });
        }

        // UserControllerからAPIを呼び出し
        using var response = await client.SendAsync(request);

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
        Assert.Equal(TestAuthUsers.AdminName, user.InsertUser);
        Assert.Equal(TestAuthUsers.AdminName, user.UpdateUser);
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
        var beforeCount = await CountUsersAsync();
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
        Assert.Equal(beforeCount, await CountUsersAsync());
    }

    /**
     * パスワードが BCrypt の上限（UTF-8 で 72 バイト）を超えるとユーザーを追加しない
     */
    [Fact]
    public async Task AddUser_password_over_bcrypt_limit_returns_bad_request()
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());
        var request = new CreateUserDto
        {
            LoginId = "longpass",
            Password = new string('a', PlainPassword.MaxNewPasswordUtf8Bytes + 1),
            Name = "長いパスワード",
            Role = "作業者"
        };

        // UserControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/MUsers/add-user", request);

        // 異常系テストを検証
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.PasswordInvalid, error?.Code);
        Assert.DoesNotContain(request.Password, error?.Message ?? "");
        Assert.Equal(3, await CountUsersAsync());
    }

    /**
     * ユーザー編集ケースごとに更新値・パスワード・エラー時のDB状態を検証する
     */
    [Theory]
    [MemberData(nameof(EditUserCases))]
    public async Task EditUser_uses_cases_and_updates_only_valid_user(EditUserApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());
        var request = new EditUserDto
        {
            Id = testCase.UserId,
            LoginId = testCase.LoginId,
            Name = testCase.Name,
            Role = testCase.Role,
            NewPassword = testCase.NewPassword
        };

        // UserControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MUsers/edit-user", request);

        // 編集応答とDBのユーザー情報を検証
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == (HttpStatusCode)testCase.ExpectedStatus,
            $"{testCase.Id}: expected {(HttpStatusCode)testCase.ExpectedStatus}, actual {response.StatusCode}: {responseBody}");
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var user = await db.MUsers.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.UserId);
        if (testCase.UserId == 999)
        {
            Assert.Null(user);
        }
        else
        {
            Assert.NotNull(user);
            if (testCase.ExpectedStatus == 200)
            {
                Assert.False(user.DeleteFlag);
                Assert.Equal(testCase.LoginId, user.LoginId);
                Assert.Equal(testCase.Name, user.Name);
                Assert.Equal(testCase.Role == "ROLE_MANAGER" ? 2 : 1, user.RoleId);
                if (testCase.NewPassword is null)
                {
                    // パスワード未指定なら既存値（シードの平文）のまま
                    Assert.Equal("pass1234", user.Password);
                }
                else
                {
                    // 新しいパスワードは BCrypt で保存され、平文では保存されない
                    Assert.True(PasswordHasher.LooksHashed(user.Password));
                    Assert.True(PasswordHasher.Verify(PlainPassword.ForVerification(testCase.NewPassword), user.Password));
                }
            }
            else if (testCase.Id == "edit-deleted-user")
            {
                Assert.True(user.DeleteFlag);
                Assert.Equal("deleted01", user.LoginId);
            }
            else
            {
                Assert.False(user.DeleteFlag);
                Assert.Equal("worker01", user.LoginId);
                Assert.Equal("作業者", user.Name);
                Assert.Equal(1, user.RoleId);
                Assert.Equal("pass1234", user.Password);
            }
        }
    }

    /**
     * ユーザー削除ケースごとに論理削除状態と対象外ユーザーを検証する
     */
    [Theory]
    [MemberData(nameof(DeleteUserCases))]
    public async Task DeleteUser_uses_cases_and_marks_only_active_user_deleted(UserDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedUsersAsync();
        using var client = CreateAuthenticatedClient(TestJwt.ForAdmin());
        var request = new EditUserDto
        {
            Id = testCase.UserId,
            LoginId = "delreq",
            Name = "削除対象",
            Role = "ROLE_WORKER"
        };

        // UserControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MUsers/delete-user", request);

        // 削除応答と論理削除の状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var user = await db.MUsers.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.UserId);
        if (testCase.UserId == 999)
        {
            Assert.Null(user);
        }
        else
        {
            Assert.NotNull(user);
            Assert.Equal(testCase.UserId == 1 || testCase.UserId == 3, user.DeleteFlag);
            Assert.Equal(testCase.UserId == 1 ? "worker01" : "deleted01", user.LoginId);
        }
    }

    public static IEnumerable<object[]> AddUserCases =>
        UserApiCases.AddUser.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditUserCases =>
        UserApiCases.EditUser.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteUserCases =>
        UserApiCases.DeleteUser.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> UnauthenticatedUserEndpointCases =>
        UserApiCases.UnauthenticatedEndpoints.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient(string? token = null)
    {
        return _factory.CreateAuthenticatedClient(token);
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
        // 認証用に投入したユーザーは数えない
        return await db.MUsers.CountAsync(user =>
            user.Id != TestAuthUsers.WorkerUserId && user.Id != TestAuthUsers.AdminUserId);
    }

    public void Dispose() => _factory.Dispose();
}
