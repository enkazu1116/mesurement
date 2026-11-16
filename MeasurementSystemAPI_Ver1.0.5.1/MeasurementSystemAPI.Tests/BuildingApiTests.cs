using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class BuildingApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public BuildingApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 現場の棟一覧から削除済み棟を除き、棟番号で並べて取得できる
     */
    [Fact]
    public async Task GetBuildingsOfSite_returns_active_buildings_in_number_order()
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MBuildings/buildings-site?siteId=1");

        // 有効な棟が棟番号順に返されることを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var buildings = await response.Content.ReadFromJsonAsync<List<BuildingViewModel>>();
        Assert.NotNull(buildings);
        Assert.Equal(
            BuildingApiCases.ListBuildings
                .Where(testCase => !testCase.Deleted)
                .OrderBy(testCase => testCase.BuildingNumber)
                .Select(testCase => testCase.Name),
            buildings.Select(building => building.BuildingName));
    }

    /**
     * 未認証では棟一覧を取得できない
     */
    [Fact]
    public async Task GetBuildingsOfSite_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MBuildings/buildings-site?siteId=1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task SeedBuildingsAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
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
        db.MSites.Add(new MSite
        {
            Id = 1,
            Customer = customer,
            Name = "テスト現場",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        foreach (var testCase in BuildingApiCases.ListBuildings)
        {
            db.MBuildings.Add(new MBuilding
            {
                Id = testCase.Id,
                SiteId = 1,
                BuildingNumber = testCase.BuildingNumber,
                BuildingName = testCase.Name,
                DeleteFlag = testCase.Deleted,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            });
        }

        await db.SaveChangesAsync();
    }

    public void Dispose() => _factory.Dispose();
}
