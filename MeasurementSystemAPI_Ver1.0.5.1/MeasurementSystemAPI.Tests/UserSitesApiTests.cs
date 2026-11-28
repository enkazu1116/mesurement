using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class UserSitesApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public UserSitesApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * ユーザーに割り当てられた有効な現場IDを取得できる
     */
    [Fact]
    public async Task GetAssigned_returns_active_site_ids()
    {
        await _database.ResetAsync();
        await SeedAssignmentsAsync();
        using var client = CreateAuthenticatedClient();

        // UserSitesControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/UserSites/user/1");

        // 削除済み割当を除いた現場IDを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var siteIds = await response.Content.ReadFromJsonAsync<List<int>>();
        Assert.NotNull(siteIds);
        Assert.Equal(UserSitesApiCases.GetAssignedExpectedSiteIds, siteIds);
    }

    /**
     * 現場IDの一覧で既存割当を置き換え、必要な割当を追加・再有効化する
     */
    [Theory]
    [MemberData(nameof(PutAssignedCases))]
    public async Task PutAssigned_replaces_assignments_and_persists_result(
        UserSitesPutApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedAssignmentsAsync();
        using var client = CreateAuthenticatedClient();

        // UserSitesControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync(
            "/api/UserSites/user/1", testCase.SiteIds);

        // 割当の置換後に対象ユーザーの有効割当が更新されたことを検証
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var assignedSiteIds = await db.Set<MAssignment>()
            .AsNoTracking()
            .Where(assignment => assignment.UserId == 1 && !assignment.DeleteFlag)
            .OrderBy(assignment => assignment.SiteId)
            .Select(assignment => assignment.SiteId)
            .ToListAsync();
        Assert.Equal(testCase.ExpectedAssignedSiteIds, assignedSiteIds);
    }

    /**
     * 未認証ではユーザーの現場割当を取得できない
     */
    [Fact]
    public async Task GetAssigned_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // UserSitesControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/UserSites/user/1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static IEnumerable<object[]> PutAssignedCases =>
        UserSitesApiCases.PutAssigned.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task SeedAssignmentsAsync()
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
            LoginId = "worker01",
            Name = "作業者",
            Password = "pass1234",
            RoleId = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        var customer = new MCustomer
        {
            Id = 1,
            Name = "テスト顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MSites.AddRange(
            CreateSite(1, customer, "現場1", now),
            CreateSite(2, customer, "現場2", now),
            CreateSite(3, customer, "現場3", now));
        await db.SaveChangesAsync();

        db.Set<MAssignment>().AddRange(
            CreateAssignment(1, 1, false, now),
            CreateAssignment(2, 1, true, now),
            CreateAssignment(3, 1, false, now));
        await db.SaveChangesAsync();
    }

    private static MSite CreateSite(int id, MCustomer customer, string name, DateTime now)
    {
        return new MSite
        {
            Id = id,
            Customer = customer,
            Name = name,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
    }

    private static MAssignment CreateAssignment(
        int siteId,
        int userId,
        bool deleted,
        DateTime now)
    {
        return new MAssignment
        {
            UserId = userId,
            SiteId = siteId,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
    }

    public void Dispose() => _factory.Dispose();
}
