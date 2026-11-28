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
public sealed class WindowNumberApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public WindowNumberApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 窓番号を追加し、DB登録内容と取得結果の配置を検証する
     */
    [Theory]
    [MemberData(nameof(AddWindowNumberCases))]
    public async Task AddWindowNumber_persists_window_and_placement(WindowNumberApiCase testCase)
    {
        await _database.ResetAsync();
        var floorPlanId = await SeedFloorPlanAsync();
        using var client = CreateAuthenticatedClient();
        var request = new List<WindowNumberViewModel>
        {
            new()
            {
                FloorPlanId = floorPlanId,
                WindowNumber = testCase.WindowNumber,
                EdgeType = testCase.EdgeType,
                PositionIndex = testCase.PositionIndex
            }
        };

        // MWindowNumberControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync("/api/MWindowNumber/add-windownumber", request);

        // 窓番号・配置・詳細情報が登録されたことを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = await db.MWindowNumbers.AsNoTracking().SingleAsync();
        var placement = await db.TWindowPlacements.AsNoTracking().SingleAsync();
        var detail = await db.TWindowDetails.AsNoTracking().SingleAsync();
        Assert.Equal(testCase.WindowNumber, windowNumber.WindowNumber);
        Assert.Equal(floorPlanId, windowNumber.FloorPlanId);
        Assert.Equal(testCase.ExpectedCellRow, placement.CellRow);
        Assert.Equal(testCase.ExpectedCellCol, placement.CellCol);
        Assert.Equal(windowNumber.Id, detail.WindowNumberId);

        // 登録した配置をGET APIから取得できることを検証
        using var getResponse = await client.GetAsync($"/api/MWindowNumber/get-windownumber?id={windowNumber.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var result = await getResponse.Content.ReadFromJsonAsync<WindowNumberViewModel>();
        Assert.NotNull(result);
        Assert.Equal(testCase.ExpectedCellRow, result.CellRow);
        Assert.Equal(testCase.ExpectedCellCol, result.CellCol);
        Assert.Equal(testCase.EdgeType == 0 ? 1 : testCase.EdgeType, result.EdgeType);
    }

    /**
     * 窓番号編集ケースごとに窓情報と配置情報の更新を検証する
     */
    [Theory]
    [MemberData(nameof(EditWindowNumberCases))]
    public async Task EditWindowNumber_uses_cases_and_persists_expected_rows(
        WindowNumberEditApiCase testCase)
    {
        await _database.ResetAsync();
        var floorPlanId = await SeedFloorPlanAsync();
        await SeedWindowNumberAsync(floorPlanId);
        using var client = CreateAuthenticatedClient();
        var request = new List<WindowNumberViewModel>
        {
            new()
            {
                Id = testCase.TargetId,
                FloorPlanId = floorPlanId,
                WindowNumber = testCase.WindowNumber,
                EdgeType = testCase.EdgeType,
                PositionIndex = testCase.PositionIndex,
                CompleteFlag = testCase.CompleteFlag,
                DeleteFlag = testCase.DeleteFlag
            }
        };

        // MWindowNumberControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync(
            "/api/MWindowNumber/edit-windownumber", request);

        // 指定された窓番号のみ更新されることを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = await db.MWindowNumbers.AsNoTracking().SingleAsync();
        if (testCase.TargetId == 999)
        {
            Assert.Equal(1, windowNumber.Id);
            Assert.Equal(1, windowNumber.WindowNumber);
            Assert.False(windowNumber.CompleteFlag);
            Assert.False(windowNumber.DeleteFlag);
            Assert.Equal(1, await db.TWindowPlacements.CountAsync());
        }
        else
        {
            Assert.Equal(testCase.WindowNumber, windowNumber.WindowNumber);
            Assert.Equal(testCase.CompleteFlag, windowNumber.CompleteFlag);
            Assert.Equal(testCase.DeleteFlag, windowNumber.DeleteFlag);
            var placement = await db.TWindowPlacements.AsNoTracking().SingleAsync();
            Assert.Equal(testCase.EdgeType, placement.EdgeType);
            Assert.Equal(testCase.PositionIndex, placement.PositionIndex);
            Assert.Equal(testCase.ExpectedCellRow, placement.CellRow);
            Assert.Equal(testCase.ExpectedCellCol, placement.CellCol);
        }
    }

    /**
     * 空の編集一覧は成功しDBに影響を与えない
     */
    [Fact]
    public async Task EditWindowNumber_with_empty_list_does_not_change_rows()
    {
        await _database.ResetAsync();
        var floorPlanId = await SeedFloorPlanAsync();
        await SeedWindowNumberAsync(floorPlanId);
        using var client = CreateAuthenticatedClient();

        // MWindowNumberControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync(
            "/api/MWindowNumber/edit-windownumber", new List<WindowNumberViewModel>());

        // 空一覧は成功し既存レコードは変わらないことを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = await db.MWindowNumbers.AsNoTracking().SingleAsync();
        Assert.Equal(1, windowNumber.WindowNumber);
        Assert.False(windowNumber.CompleteFlag);
        Assert.False(windowNumber.DeleteFlag);
    }

    /**
     * 認証されていない場合は窓番号を取得できない
     */
    [Fact]
    public async Task GetWindowNumber_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MWindowNumberControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MWindowNumber/get-windownumber?id=1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static IEnumerable<object[]> AddWindowNumberCases =>
        WindowNumberApiCases.AddWindowNumber.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditWindowNumberCases =>
        WindowNumberApiCases.EditWindowNumber.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task<int> SeedFloorPlanAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var customer = new MCustomer
        {
            Name = "テスト顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var site = new MSite
        {
            Name = "テスト現場",
            Customer = customer,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var building = new MBuilding
        {
            Site = site,
            BuildingNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var floor = new MFloor
        {
            Building = building,
            FloorNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var room = new MRoom
        {
            Floor = floor,
            RoomNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var floorPlan = new MFloorPlan
        {
            Room = room,
            WallNumber = 4,
            EntrancePositionNumber = 1,
            Name = "テスト平面図",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MFloorPlans.Add(floorPlan);
        await db.SaveChangesAsync();
        return floorPlan.Id;
    }

    private async Task SeedWindowNumberAsync(int floorPlanId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MWindowNumbers.Add(new MWindowNumber
        {
            Id = 1,
            FloorPlanId = floorPlanId,
            WindowNumber = 1,
            WallNumber = 1,
            PositionNumber = 1,
            CompleteFlag = false,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
        db.TWindowPlacements.Add(new TWindowPlacement
        {
            WindowNumberId = 1,
            CellRow = 1,
            CellCol = 1,
            EdgeType = 1,
            PositionIndex = 1,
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
