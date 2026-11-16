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
        await SeedListFloorCasesAsync(hierarchy.BuildingId);
        using var client = CreateAuthenticatedClient();

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            $"/api/MFloors/floors-building?buildingId={hierarchy.BuildingId}");

        // 階と部屋の構成を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var floors = await response.Content.ReadFromJsonAsync<List<FloorViewModel>>();
        Assert.NotNull(floors);
        Assert.Equal(FloorsApiCases.GetFloorsExpectedNumbers, floors.Select(floor => floor.FloorNumber));
        var floor = Assert.Single(floors, row => row.FloorNumber == 1);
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

    /**
     * 階追加ケースごとに追加後の階番号とDB状態を検証する
     */
    [Theory]
    [MemberData(nameof(AddFloorCases))]
    public async Task AddFloor_uses_cases_and_persists_floor(FloorWriteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            $"/api/MFloors/add-floor?buildingId={hierarchy.BuildingId}" +
            $"&floorNumber={testCase.FloorNumber}", null);

        // 階の作成結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var floor = await db.MFloors.AsNoTracking()
            .SingleAsync(row => row.BuildingId == hierarchy.BuildingId
                && row.FloorNumber == testCase.FloorNumber);
        Assert.False(floor.DeleteFlag);
    }

    /**
     * 階の編集ケースごとに更新と未存在・削除済みIDの扱いを検証する
     * 現行APIは無効なCreatedAtAction名により更新後に500を返す
     */
    [Theory]
    [MemberData(nameof(EditFloorCases))]
    public async Task EditFloor_uses_cases_and_updates_only_active_floor(FloorWriteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        if (testCase.TargetId == 2)
        {
            await SeedDeletedFloorAsync(hierarchy.BuildingId);
        }
        using var client = CreateAuthenticatedClient();
        var targetId = testCase.Id == "edit-active-floor"
            ? hierarchy.FloorId
            : testCase.TargetId;
        var request = new FloorViewModel
        {
            Id = targetId,
            FloorNumber = testCase.FloorNumber
        };

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/MFloors/edit-floor", request);

        // 編集結果と応答ステータスを検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MFloors.AsNoTracking()
            .SingleOrDefaultAsync(floor => floor.Id == targetId);
        if (targetId == 999)
        {
            Assert.Null(row);
        }
        else if (testCase.Id == "edit-deleted-floor")
        {
            Assert.NotNull(row);
            Assert.Equal(2, row.FloorNumber);
            Assert.True(row.DeleteFlag);
        }
        else
        {
            Assert.NotNull(row);
            Assert.Equal(testCase.Id == "edit-active-floor" ? testCase.FloorNumber : 1, row.FloorNumber);
        }
    }

    /**
     * 階複製ケースごとに新しい階と部屋のコピー結果を検証する
     * 現行APIは複製を保存した後、CreatedAtActionのURL生成に失敗して500を返す
     */
    [Theory]
    [MemberData(nameof(CopyFloorCases))]
    public async Task CopyFloor_uses_cases_and_copies_floor_hierarchy(FloorCopyApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        using var client = CreateAuthenticatedClient();
        var sourceFloorId = testCase.SourceFloorId == 1
            ? hierarchy.FloorId
            : testCase.SourceFloorId;
        var path = testCase.Id == "copy-missing-source"
            ? $"/api/MFloors/copy-floor-append?sourceFloorId={sourceFloorId}" +
              $"&newFloorNumber={testCase.NewFloorNumber}&copyRooms={testCase.CopyRooms}&renumberRooms={testCase.RenumberRooms}"
            : testCase.Id == "copy-floor-append"
                ? $"/api/MFloors/copy-floor-append?sourceFloorId={sourceFloorId}" +
                  $"&newFloorNumber={testCase.NewFloorNumber}&copyRooms={testCase.CopyRooms}&renumberRooms={testCase.RenumberRooms}"
                : $"/api/MFloors/copy-floor-insertbefore?buildingId={hierarchy.BuildingId}" +
                  $"&sourceFloorId={sourceFloorId}&newFloorNumber={testCase.NewFloorNumber}" +
                  $"&anchorFloorNumber={testCase.AnchorFloorNumber}&copyRooms={testCase.CopyRooms}" +
                  $"&renumberRooms={testCase.RenumberRooms}";

        // MFloorsControllerからAPIを呼び出し
        using var response = await client.PostAsync(path, null);

        // 階複製のステータスと複製データを検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        if (testCase.ExpectedStatus == 404)
        {
            Assert.Equal(1, await db.MFloors.CountAsync());
        }
        else
        {
            var copiedFloor = await db.MFloors.AsNoTracking()
                .SingleAsync(floor => floor.BuildingId == hierarchy.BuildingId
                    && floor.FloorNumber == testCase.NewFloorNumber);
            Assert.False(copiedFloor.DeleteFlag);
            var copiedRoom = await db.MRooms.AsNoTracking()
                .SingleAsync(room => room.FloorId == copiedFloor.Id);
            Assert.Equal(testCase.ExpectedCopiedRoomNumber, copiedRoom.RoomNumber);
            Assert.Single(await db.MFloorPlans.AsNoTracking()
                .Where(floorPlan => floorPlan.RoomId == copiedRoom.Id).ToListAsync());
        }
    }

    /**
     * 階削除ケースごとに論理削除の状態を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteFloorCases))]
    public async Task DeleteFloor_uses_cases_and_soft_deletes_floor(FloorDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        if (testCase.TargetId == 2)
        {
            await SeedDeletedFloorAsync(hierarchy.BuildingId);
        }
        using var client = CreateAuthenticatedClient();

        // MFloorsControllerからAPIを呼び出し
        var targetId = testCase.Id == "delete-active-floor"
            ? hierarchy.FloorId
            : testCase.TargetId;
        using var response = await client.PutAsync(
            $"/api/MFloors/delete-floor?floorId={targetId}", null);

        // 階の論理削除結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MFloors.AsNoTracking()
            .SingleOrDefaultAsync(floor => floor.Id == targetId);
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

    public static IEnumerable<object[]> AddFloorCases =>
        FloorsApiCases.AddFloor.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditFloorCases =>
        FloorsApiCases.EditFloor.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteFloorCases =>
        FloorsApiCases.DeleteFloor.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> CopyFloorCases =>
        FloorsApiCases.CopyFloor.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task SeedListFloorCasesAsync(int buildingId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        foreach (var testCase in FloorsApiCases.ListFloorSeeds)
        {
            db.MFloors.Add(new MFloor
            {
                Id = testCase.Id,
                BuildingId = buildingId,
                FloorNumber = testCase.FloorNumber,
                DeleteFlag = testCase.Deleted,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            });
        }

        await db.SaveChangesAsync();
    }

    private async Task SeedDeletedFloorAsync(int buildingId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MFloors.Add(new MFloor
        {
            Id = 2,
            BuildingId = buildingId,
            FloorNumber = 2,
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
