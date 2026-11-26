using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class WindowNumberServiceTests
{
    public static IEnumerable<object[]> GetWindowNumberCases =>
        WindowNumberServiceCases.GetWindowNumberCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddWindowNumberCases =>
        WindowNumberServiceCases.AddWindowNumberCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditWindowNumberCases =>
        WindowNumberServiceCases.EditWindowNumberCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、窓番取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetWindowNumberCases))]
    public async Task GetWindowNumber_uses_shared_cases(WindowNumberServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberService(ctx.Api);

        // WindowNumberService から窓番取得 API を呼び出し
        var result = await service.GetWindowNumber(60);

        // get-windownumber へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MWindowNumber/get-windownumber", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=60", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(60, result!.Id);
            Assert.Equal(1, result.WindowNumber);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、窓番追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddWindowNumberCases))]
    public async Task AddWindowNumber_uses_shared_cases(WindowNumberServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberService(ctx.Api);
        var models = new List<WindowNumberViewModel>
        {
            new()
            {
                Id = 0,
                FloorPlanId = 50,
                WindowNumber = 1,
                CellRow = 1,
                CellCol = 2,
                EdgeType = 1,
                PositionIndex = 2
            }
        };

        // WindowNumberService から窓番追加 API を呼び出し
        var result = await service.AddWindowNumber(models);

        // add-windownumber へ POST JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.EndsWith("/MWindowNumber/add-windownumber", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(JsonValueKind.Array, body.RootElement.ValueKind);
            Assert.Equal(50, body.RootElement[0].GetProperty("floorPlanId").GetInt32());
            Assert.Equal(1, body.RootElement[0].GetProperty("windowNumber").GetInt32());
        }

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }

    /**
     * テストケースを使用し、窓番編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditWindowNumberCases))]
    public async Task EditWindowNumber_uses_shared_cases(WindowNumberServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberService(ctx.Api);
        var models = new List<WindowNumberViewModel>
        {
            new() { Id = 60, FloorPlanId = 50, WindowNumber = 2, DeleteFlag = false }
        };

        // WindowNumberService から窓番編集 API を呼び出し
        var result = await service.EditWindowNumber(models);

        // edit-windownumber へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MWindowNumber/edit-windownumber", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(60, body.RootElement[0].GetProperty("id").GetInt32());
            Assert.Equal(2, body.RootElement[0].GetProperty("windowNumber").GetInt32());
        }

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // HTTP エラーでもレスポンスは戻り値として残る
            Assert.NotNull(result);
            Assert.False(result!.IsSuccessStatusCode);
        }
    }
}
