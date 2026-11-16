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

    /**
     * 部屋挿入ケースごとに新しい部屋と既存部屋の採番結果を検証する
     */
    [Theory]
    [MemberData(nameof(InsertRoomBeforeCases))]
    public async Task InsertRoomBefore_uses_cases_and_shifts_existing_rooms(RoomInsertApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            $"/api/MRooms/insert-room-before?floorId={hierarchy.FloorId}" +
            $"&insertRoomNumber={testCase.InsertRoomNumber}" +
            $"&floorPlanTemplateId={testCase.FloorPlanTemplateId}", null);

        // 挿入した部屋と、番号をずらした既存部屋を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.MRooms.CountAsync());
        Assert.True(await db.MRooms.AnyAsync(room => room.Id == hierarchy.RoomId
            && room.RoomNumber == testCase.ExpectedExistingRoomNumber));
        var insertedRoom = await db.MRooms.AsNoTracking()
            .SingleAsync(room => room.FloorId == hierarchy.FloorId
                && room.RoomNumber == testCase.InsertRoomNumber);
        Assert.True(await db.MFloorPlans.AnyAsync(floorPlan => floorPlan.RoomId == insertedRoom.Id));
    }

    /**
     * 部屋複製ケースごとに部屋と平面図の複製結果を検証する
     */
    [Theory]
    [MemberData(nameof(CopyRoomCases))]
    public async Task CopyRoom_uses_cases_and_copies_room_plan(RoomCopyApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var sourceRoomId = testCase.SourceRoomId == 1
            ? hierarchy.RoomId
            : testCase.SourceRoomId;
        using var client = CreateAuthenticatedClient();
        var path = testCase.Id == "copy-room-insert-before"
            ? $"/api/MRooms/copy-room-insertbefore?floorId={hierarchy.FloorId}" +
              $"&sourceRoomId={sourceRoomId}&newRoomNumber={testCase.NewRoomNumber}" +
              $"&anchorRoomNumber={testCase.AnchorRoomNumber}"
            : $"/api/MRooms/copy-room-append?floorId={hierarchy.FloorId}" +
              $"&sourceRoomId={sourceRoomId}&newRoomNumber={testCase.NewRoomNumber}";

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PostAsync(path, null);

        // 複製結果をDBで検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        if (testCase.ExpectedStatus == (int)HttpStatusCode.BadRequest)
        {
            Assert.Equal(1, await db.MRooms.CountAsync());
        }
        else
        {
            var copiedRoom = await db.MRooms.AsNoTracking()
                .SingleAsync(room => room.FloorId == hierarchy.FloorId
                    && room.RoomNumber == testCase.NewRoomNumber);
            var copiedPlan = await db.MFloorPlans.AsNoTracking()
                .SingleAsync(floorPlan => floorPlan.RoomId == copiedRoom.Id);
            Assert.Equal("テスト平面図", copiedPlan.Name);
            var source = await db.MRooms.AsNoTracking()
                .SingleAsync(room => room.Id == hierarchy.RoomId);
            Assert.Equal(testCase.ExpectedSourceRoomNumber, source.RoomNumber);
        }
    }

    /**
     * 部屋編集ケースごとに更新・未存在・削除済みIDの扱いを検証する
     * 現行APIは無効なCreatedAtAction名により更新後に500を返す
     */
    [Theory]
    [MemberData(nameof(EditRoomCases))]
    public async Task EditRoom_uses_cases_and_updates_only_active_room(RoomWriteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var targetId = testCase.Id == "edit-existing-room"
            ? hierarchy.RoomId
            : testCase.TargetId;
        if (testCase.Id == "edit-deleted-room")
        {
            await SeedDeletedRoomAsync(hierarchy.FloorId);
        }
        using var client = CreateAuthenticatedClient();
        var request = new RoomViewModel
        {
            Id = targetId,
            RoomNumber = testCase.RoomNumber,
            UpdateDateTime = string.Empty
        };

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MRooms/edit-room", request);

        // 応答とDB上の部屋番号を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MRooms.AsNoTracking()
            .SingleOrDefaultAsync(room => room.Id == targetId);
        if (targetId == 999)
        {
            Assert.Null(row);
        }
        else if (testCase.Id == "edit-deleted-room")
        {
            Assert.NotNull(row);
            Assert.Equal(2, row.RoomNumber);
            Assert.True(row.DeleteFlag);
        }
        else
        {
            Assert.NotNull(row);
            Assert.Equal(testCase.RoomNumber, row.RoomNumber);
        }
    }

    /**
     * 部屋削除ケースごとに論理削除の結果を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteRoomCases))]
    public async Task DeleteRoom_uses_cases_and_soft_deletes_room(RoomDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var targetId = testCase.Id == "delete-active-room"
            ? hierarchy.RoomId
            : testCase.TargetId;
        if (testCase.Id == "delete-already-deleted-room")
        {
            await SeedDeletedRoomAsync(hierarchy.FloorId);
        }
        using var client = CreateAuthenticatedClient();

        // MRoomsControllerからAPIを呼び出し
        using var response = await client.PutAsync(
            $"/api/MRooms/delete-room?roomId={targetId}", null);

        // 部屋の論理削除結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MRooms.AsNoTracking()
            .SingleOrDefaultAsync(room => room.Id == targetId);
        if (targetId == 999)
        {
            Assert.Null(row);
        }
        else
        {
            Assert.NotNull(row);
            Assert.True(row.DeleteFlag);
            Assert.Equal("integration-worker", row.UpdateUser);
        }
    }

    public static IEnumerable<object[]> InsertRoomBeforeCases =>
        RoomApiCases.InsertRoomBefore.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> CopyRoomCases =>
        RoomApiCases.CopyRoom.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditRoomCases =>
        RoomApiCases.EditRoom.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteRoomCases =>
        RoomApiCases.DeleteRoom.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> AddRoomCases =>
        RoomApiCases.AddRoom.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task SeedDeletedRoomAsync(int floorId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MRooms.Add(new MRoom
        {
            Id = 2,
            FloorId = floorId,
            RoomNumber = 2,
            DeleteFlag = true,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    public void Dispose() => _factory.Dispose();
}
