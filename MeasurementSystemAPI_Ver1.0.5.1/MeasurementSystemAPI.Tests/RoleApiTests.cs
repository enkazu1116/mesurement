using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class RoleApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public RoleApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * ロール一覧は認証済みユーザーが取得でき、削除済みロールを除外する
     */
    [Fact]
    public async Task GetRoles_returns_active_roles_with_display_names()
    {
        await _database.ResetAsync();
        await SeedRolesAsync();
        using var client = CreateAuthenticatedClient();

        // MRolesControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MRoles/roles");

        // レスポンスを取得し、ロール名と削除済みデータの除外を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content.ReadFromJsonAsync<List<RoleDto>>();
        Assert.NotNull(roles);
        var seededRoleNames = roles
            .Where(role => role.Id is not (TestAuthUsers.WorkerRoleId or TestAuthUsers.ManagerRoleId))
            .Select(role => role.Name);
        Assert.Equal(new[] { "作業者", "管理者" }, seededRoleNames);
    }

    /**
     * 未認証ではロール一覧を取得できない
     */
    [Fact]
    public async Task GetRoles_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MRolesControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MRoles/roles");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        return _factory.CreateAuthenticatedClient();
    }

    private async Task SeedRolesAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var now = new DateTime(2026, 1, 1);
        db.MRoles.AddRange(
            CreateRole(1, "ROLE_WORKER", false, now),
            CreateRole(2, "ROLE_MANAGER", false, now),
            CreateRole(3, "ROLE_DELETED", true, now));
        await db.SaveChangesAsync();
    }

    private static MRole CreateRole(int id, string name, bool deleted, DateTime now)
    {
        return new MRole
        {
            Id = id,
            Name = name,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
    }

    public void Dispose() => _factory.Dispose();
}
