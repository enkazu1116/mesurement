using System.Net;
using System.Net.Http.Headers;
using MeasurementSystemAPI;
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

    public static IEnumerable<object[]> AddSiteCases =>
        SiteApiCases.AddSite.Select(testCase => new object[] { testCase });

    private static string QueryString(Dictionary<string, string?> values) =>
        string.Join("&", values
            .Where(pair => pair.Value is not null)
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value!)}"));

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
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

    public void Dispose() => _factory.Dispose();
}
