using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class SiteApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public SiteApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 現場追加の入力ケースごとにレスポンスとDB登録内容を検証する
     */
    [Theory]
    [MemberData(nameof(AddSiteCases))]
    public async Task AddSite_uses_shared_cases_and_persists_site(SiteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedCustomerAsync();
        using var client = CreateAuthenticatedClient();
        var query = new Dictionary<string, string?>
        {
            ["customerId"] = "1",
            ["siteCode"] = testCase.SiteCode,
            ["siteName"] = testCase.SiteName
        };

        // MSitesControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            "/api/MSites/add-site?" + QueryString(query), null);

        // 期待するステータスコードとメッセージを検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        if (testCase.ExpectedMessage is not null)
        {
            Assert.Contains(testCase.ExpectedMessage, body);
        }

        // 統合テスト用DBから登録結果を取得
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var sites = await db.MSites.AsNoTracking().ToListAsync();
        if (testCase.ExpectedStatus == (int)HttpStatusCode.OK)
        {
            var site = Assert.Single(sites);
            Assert.Equal(testCase.SiteCode, site.Code);
            Assert.Equal(testCase.SiteName, site.Name);
            Assert.False(site.DeleteFlag);
        }
        else
        {
            Assert.Empty(sites);
        }
    }

    /**
     * 未認証では現場を追加できない
     */
    [Fact]
    public async Task AddSite_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MSitesControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            "/api/MSites/add-site?customerId=1&siteCode=S001&siteName=テスト現場", null);

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 現場一覧APIのロールごとに有効現場と割当なしの応答を検証する
     */
    [Theory]
    [MemberData(nameof(GetSitesCases))]
    public async Task GetSitesOfCustomer_uses_role_cases_and_excludes_deleted_sites(
        SiteListApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedSitesAsync();
        using var client = CreateAuthenticatedClient(
            testCase.IsAdmin ? TestJwt.ForAdmin() : TestJwt.ForWorker());

        // MSitesControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MSites/sites-customer?customerId=1");

        // ロール別の現場一覧を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        if (testCase.ExpectedStatus == 200)
        {
            var sites = await response.Content.ReadFromJsonAsync<List<SiteViewModel>>();
            Assert.NotNull(sites);
            Assert.Equal(testCase.ExpectedSiteCodes, sites.Select(site => site.Code));
        }
    }

    /**
     * 現場編集ケースごとに更新項目・未存在・削除済みIDの扱いを検証する
     */
    [Theory]
    [MemberData(nameof(EditSiteCases))]
    public async Task EditSite_uses_cases_and_updates_only_active_site(SiteEditApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedSitesAsync();
        using var client = CreateAuthenticatedClient();
        var request = new SiteViewModel
        {
            Id = testCase.SiteId,
            Code = testCase.Code,
            Name = testCase.Name,
            Complete = testCase.Complete
        };

        // MSitesControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MSites/edit-site", request);

        // 現場編集の応答とDB状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var site = await db.MSites.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.SiteId);
        if (testCase.SiteId == 999)
        {
            Assert.Null(site);
        }
        else
        {
            Assert.NotNull(site);
            if (testCase.ExpectedStatus == 200)
            {
                Assert.Equal(testCase.Code, site.Code);
                Assert.Equal(testCase.Name, site.Name);
                Assert.Equal(testCase.Complete, site.Complete);
            }
            else
            {
                Assert.Equal(testCase.Id == "edit-deleted-site" ? "S002" : "S001", site.Code);
                Assert.Equal(testCase.Id == "edit-deleted-site", site.DeleteFlag);
            }
        }
    }

    /**
     * 現場削除ケースごとに論理削除と対象外データを検証する
     */
    [Theory]
    [MemberData(nameof(DeleteSiteCases))]
    public async Task DeleteSite_uses_cases_and_marks_only_active_site_deleted(SiteDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedSitesAsync();
        using var client = CreateAuthenticatedClient();

        // MSitesControllerからAPIを呼び出し
        using var response = await client.PutAsync($"/api/MSites/delete-site?id={testCase.SiteId}", null);

        // 現場削除の応答とDB状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var site = await db.MSites.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.SiteId);
        if (testCase.SiteId == 999)
        {
            Assert.Null(site);
        }
        else
        {
            Assert.NotNull(site);
            Assert.Equal(testCase.SiteId == 1 || testCase.SeedDeleted, site.DeleteFlag);
        }
    }

    public static IEnumerable<object[]> AddSiteCases =>
        SiteApiCases.AddSite.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditSiteCases =>
        SiteApiCases.EditSite.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteSiteCases =>
        SiteApiCases.DeleteSite.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> GetSitesCases =>
        SiteApiCases.GetSites.Select(testCase => new object[] { testCase });

    private static string QueryString(Dictionary<string, string?> values) =>
        string.Join("&", values
            .Where(pair => pair.Value is not null)
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value!)}"));

    private HttpClient CreateAuthenticatedClient()
        => CreateAuthenticatedClient(TestJwt.ForWorker());

    private HttpClient CreateAuthenticatedClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", token);
        return client;
    }

    private async Task SeedCustomerAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MCustomers.Add(new MCustomer
        {
            Id = 1,
            Name = "テスト顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    private async Task SeedSitesAsync()
    {
        await SeedCustomerAsync();
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MSites.AddRange(
            CreateSite(1, "S001", "テスト現場", false, now),
            CreateSite(2, "S002", "削除済み現場", true, now),
            CreateSite(3, "S003", "テスト現場3", false, now));
        await db.SaveChangesAsync();
    }

    private static MSite CreateSite(int id, string code, string name, bool deleted, DateTime now) =>
        new()
        {
            Id = id,
            CustomerId = 1,
            Code = code,
            Name = name,
            Complete = false,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };

    public void Dispose() => _factory.Dispose();
}
