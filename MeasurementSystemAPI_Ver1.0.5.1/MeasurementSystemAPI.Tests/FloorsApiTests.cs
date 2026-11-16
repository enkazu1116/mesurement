using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class FloorsApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public FloorsApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 建物の階一覧と各階の部屋を取得できる
     */
    [Fact]
    public async Task GetFloorsOfBuilding_returns_floors_with_rooms()
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            $"/api/MFloors/floors-building?buildingId={hierarchy.BuildingId}");

        // 階と部屋の構成を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var floors = await response.Content.ReadFromJsonAsync<List<FloorViewModel>>();
        Assert.NotNull(floors);
        Assert.Equal(FloorsApiCases.GetFloorsExpectedNumbers, floors.Select(floor => floor.FloorNumber));
        var floor = Assert.Single(floors);
        Assert.Equal(1, Assert.Single(floor.Rooms).RoomNumber);
    }

    /**
     * 未認証では階一覧を取得できない
     */
    [Fact]
    public async Task GetFloorsOfBuilding_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MFloors/floors-building?buildingId=1");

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

    public void Dispose() => _factory.Dispose();
}
