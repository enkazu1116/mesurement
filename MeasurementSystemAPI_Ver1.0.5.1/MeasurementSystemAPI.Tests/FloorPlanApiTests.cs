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

    /**
     * 平面図編集ケースごとに属性更新と無効セルの置き換え・削除を検証する
     */
    [Theory]
    [MemberData(nameof(EditFloorPlanCases))]
    public async Task EditFloorPlan_uses_cases_and_replaces_disabled_cells(FloorPlanEditApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        await SeedDisabledCellAsync(hierarchy.FloorPlanId);
        using var client = CreateAuthenticatedClient();
        var floorPlanId = testCase.FloorPlanId == 1
            ? hierarchy.FloorPlanId
            : testCase.FloorPlanId;
        var request = new FloorPlanViewModel
        {
            Id = floorPlanId,
            RoomId = hierarchy.RoomId,
            WallNumber = testCase.WallNumber,
            EntrancePositionNumber = testCase.EntrancePositionNumber,
            Name = testCase.Name,
            InsertUser = "test-seed",
            InsertDateTime = "2026/01/01 00:00:00",
            UpdateUser = "test-update",
            UpdateDateTime = "2026/01/01 00:00:00",
            DisabledCells = testCase.DisabledCells
                .Select(cell => new DisabledCellViewModel
                {
                    RowNumber = cell.RowNumber,
                    ColNumber = cell.ColNumber
                })
                .ToList()
        };

        // MFloorPlanControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MFloorPlan/edit-floorplan", request);

        // 平面図の更新結果と有効な無効セルを検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var floorPlan = await db.MFloorPlans.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == floorPlanId);
        if (testCase.Id == "edit-missing-floor-plan")
        {
            Assert.Null(floorPlan);
        }
        else
        {
            Assert.NotNull(floorPlan);
            Assert.Equal(testCase.Name, floorPlan.Name);
            Assert.Equal(testCase.WallNumber, floorPlan.WallNumber);
            var cells = await db.TFloorPlanDisabledCells.AsNoTracking()
                .Where(cell => cell.FloorPlanId == floorPlanId)
                .ToListAsync();
            var previousCell = Assert.Single(cells, cell => cell.RowNumber == 1 && cell.ColNumber == 1);
            Assert.True(previousCell.DeleteFlag);
            Assert.Equal(
                testCase.DisabledCells.Select(cell => (cell.RowNumber, cell.ColNumber)),
                cells.Where(cell => !cell.DeleteFlag)
                    .Select(cell => (cell.RowNumber, cell.ColNumber)));
        }
    }

    public static IEnumerable<object[]> EditFloorPlanCases =>
        FloorPlanApiCases.EditFloorPlan.Select(testCase => new object[] { testCase });

    private async Task SeedDisabledCellAsync(int floorPlanId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.TFloorPlanDisabledCells.Add(new TFloorPlanDisabledCell
        {
            FloorPlanId = floorPlanId,
            RowNumber = 1,
            ColNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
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
