using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class FloorPlanApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public FloorPlanApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 部屋の平面図と空の窓一覧を取得できる
     */
    [Fact]
    public async Task GetFloorPlansOfRoom_returns_floor_plan_with_no_windows()
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();

        // MFloorPlanControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            $"/api/MFloorPlan/floorplans-room?roomId={hierarchy.RoomId}");

        // 平面図情報と窓数を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var floorPlan = await response.Content.ReadFromJsonAsync<FloorPlanViewModel>();
        Assert.NotNull(floorPlan);
        Assert.Equal(FloorPlanApiCases.GetFloorPlan.ExpectedName, floorPlan.Name);
        Assert.Equal(FloorPlanApiCases.GetFloorPlan.ExpectedWindowCount, floorPlan.Windows.Count);
    }

    /**
     * 部屋に平面図がない場合はNotFoundを返す
     */
    [Fact]
    public async Task GetFloorPlansOfRoom_missing_room_returns_not_found()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MFloorPlan/floorplans-room?roomId=999");

        // 対象データがないことを検証
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
