using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class WindowDetailApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public WindowDetailApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 窓番号に紐づく窓詳細を取得できる
     */
    [Fact]
    public async Task GetWindowDetail_returns_saved_detail()
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var testCase = WindowDetailApiCases.GetWindowDetail;
        var windowNumberId = await SeedWindowDetailAsync(hierarchy.FloorPlanId, testCase);
        using var client = CreateAuthenticatedClient();

        // WindowDetailControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            $"/api/WindowDetail/getwindowdetail?windowNumberId={windowNumberId}");

        // 登録済みの窓詳細を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<WindowDetailDto>();
        Assert.NotNull(detail);
        Assert.Equal(testCase.WindowNumber, detail.WindowNumber);
        Assert.Equal(testCase.Manufacturer, detail.Manufacturer);
        Assert.Equal(testCase.ModelNumber, detail.ModelNumber);
        Assert.Equal(testCase.FrameEstimate, detail.FrameEstimate);
    }

    /**
     * 詳細が存在しない窓番号ではNotFoundを返す
     */
    [Fact]
    public async Task GetWindowDetail_missing_window_returns_not_found()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // WindowDetailControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/WindowDetail/getwindowdetail?windowNumberId=999");

        // 対象データがないことを検証
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /**
     * 窓詳細編集ケースごとに更新結果と未登録IDの応答を検証する
     */
    [Theory]
    [MemberData(nameof(EditWindowDetailCases))]
    public async Task EditWindowDetail_uses_cases_and_updates_detail(WindowDetailEditApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var windowNumberId = await SeedWindowDetailAsync(
            hierarchy.FloorPlanId,
            WindowDetailApiCases.GetWindowDetail);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var detailId = testCase.DetailId == 1
            ? await db.TWindowDetails.Select(row => row.Id).SingleAsync()
            : testCase.DetailId;
        using var client = CreateAuthenticatedClient();
        var request = new WindowDetailDto
        {
            Id = detailId,
            WindowNumberId = windowNumberId,
            WindowNumber = 1,
            Manufacturer = testCase.Manufacturer,
            ModelNumber = testCase.ModelNumber,
            FrameEstimate = testCase.FrameEstimate,
            UpdateUser = "test-update",
            UpdateDateTime = new DateTime(2026, 2, 1)
        };

        // WindowDetailControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/WindowDetail/edit-windowdetail", request);

        // 窓詳細の更新結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var detail = await db.TWindowDetails.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == detailId);
        if (testCase.Id == "edit-missing-detail")
        {
            Assert.Null(detail);
        }
        else
        {
            Assert.NotNull(detail);
            Assert.Equal(testCase.Manufacturer, detail.Manufacturer);
            Assert.Equal(testCase.ModelNumber, detail.ModelNumber);
            Assert.Equal(testCase.FrameEstimate, detail.FrameEstimate);
        }
    }

    /**
     * 窓詳細削除APIが現在はDBを変更しないことをID別に検証する
     */
    [Theory]
    [MemberData(nameof(DeleteWindowDetailCases))]
    public async Task DeleteWindowDetail_records_current_no_op_behavior(WindowDetailDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var windowNumberId = await SeedWindowDetailAsync(
            hierarchy.FloorPlanId,
            WindowDetailApiCases.GetWindowDetail);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var detailId = testCase.DetailId == 1
            ? await db.TWindowDetails.Select(row => row.Id).SingleAsync()
            : testCase.DetailId;
        using var client = CreateAuthenticatedClient();

        // WindowDetailControllerからAPIを呼び出し
        using var response = await client.DeleteAsync($"/api/WindowDetail/{detailId}");

        // 削除エンドポイントの現在の応答とDB状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var detail = await db.TWindowDetails.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == detailId);
        if (testCase.Id == "delete-missing-detail")
        {
            Assert.Null(detail);
        }
        else
        {
            Assert.NotNull(detail);
            Assert.Equal(windowNumberId, detail.WindowNumberId);
            Assert.Equal("テストメーカー", detail.Manufacturer);
        }
    }

    public static IEnumerable<object[]> EditWindowDetailCases =>
        WindowDetailApiCases.EditWindowDetail.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteWindowDetailCases =>
        WindowDetailApiCases.DeleteWindowDetail.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task<int> SeedWindowDetailAsync(int floorPlanId, WindowDetailApiCase testCase)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = new MWindowNumber
        {
            FloorPlanId = floorPlanId,
            WindowNumber = testCase.WindowNumber,
            WallNumber = 1,
            PositionNumber = 1,
            CompleteFlag = false,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MWindowNumbers.Add(windowNumber);
        await db.SaveChangesAsync();
        db.TWindowDetails.Add(new TWindowDetail
        {
            WindowNumberId = windowNumber.Id,
            Manufacturer = testCase.Manufacturer,
            ModelNumber = testCase.ModelNumber,
            FrameEstimate = testCase.FrameEstimate,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
        return windowNumber.Id;
    }

    public void Dispose() => _factory.Dispose();
}
