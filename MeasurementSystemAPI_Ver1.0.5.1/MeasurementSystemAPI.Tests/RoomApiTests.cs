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
public sealed class RoomApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public RoomApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 部屋を追加して既定の平面図が作成されたことを検証する
     */
    [Theory]
    [MemberData(nameof(AddRoomCases))]
    public async Task AddRoom_creates_room_and_default_floor_plan(RoomApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            $"/api/MRooms/add-room?floorId={hierarchy.FloorId}" +
            $"&roomNumber={testCase.RoomNumber}&floorPlanTemplateId={testCase.FloorPlanTemplateId}",
            null);

        // レスポンスと登録された部屋を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var room = await response.Content.ReadFromJsonAsync<RoomViewModel>();
        Assert.NotNull(room);
        Assert.Equal(testCase.RoomNumber, room.RoomNumber);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var savedRoom = await db.MRooms.AsNoTracking()
            .SingleAsync(row => row.Id == room.Id);
        var floorPlan = await db.MFloorPlans.AsNoTracking()
            .SingleAsync(row => row.RoomId == room.Id);
        Assert.Equal(hierarchy.FloorId, savedRoom.FloorId);
        Assert.Equal(1, floorPlan.WallNumber);
        Assert.Equal(1, floorPlan.EntrancePositionNumber);
        Assert.Equal(string.Empty, floorPlan.Name);
    }

    /**
     * 未認証では部屋を追加できない
     */
    [Fact]
    public async Task AddRoom_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            "/api/MRooms/add-room?floorId=1&roomNumber=2&floorPlanTemplateId=0", null);

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static IEnumerable<object[]> AddRoomCases =>
        RoomApiCases.AddRoom.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    public void Dispose() => _factory.Dispose();
}
