using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class FloorServiceTests
{
    public static IEnumerable<object[]> GetFloorsCases =>
        FloorServiceCases.GetFloorsCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddFloorCases =>
        FloorServiceCases.AddFloorCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditFloorCases =>
        FloorServiceCases.EditFloorCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> CopyFloorCases =>
        FloorServiceCases.CopyFloorCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> DeleteFloorCases =>
        FloorServiceCases.DeleteFloorCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、階一覧取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetFloorsCases))]
    public async Task GetFloors_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);

        // FloorService から階一覧 API を呼び出し
        var result = await service.GetFloors(20);

        // floors-building へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MFloors/floors-building", request.RequestUri!.AbsoluteUri);
        Assert.Contains("buildingId=20", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Single(result!);
            Assert.Equal(1, result![0].FloorNumber);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、階追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddFloorCases))]
    public async Task AddFloor_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);

        // FloorService から階追加 API を呼び出し
        var result = await service.AddFloor(20, 2);

        // add-floor へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MFloors/add-floor", request.RequestUri!.AbsoluteUri);
        Assert.Contains("buildingId=20", request.RequestUri.Query);
        Assert.Contains("floorNumber=2", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.True(result!.IsSuccessStatusCode);
        }
        else
        {
            // AddFloor は失敗時に catch で null を返す
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、階編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditFloorCases))]
    public async Task EditFloor_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);
        var model = new FloorViewModel { Id = 30, FloorNumber = 3 };

        // FloorService から階編集 API を呼び出し
        var result = await service.EditFloor(model);

        // edit-floor へ POST JSON していることを検証（PUT ではない）
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.EndsWith("/MFloors/edit-floor", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(30, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal(3, body.RootElement.GetProperty("floorNumber").GetInt32());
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
     * テストケースを使用し、階の末尾複写を検証する
     */
    [Theory]
    [MemberData(nameof(CopyFloorCases))]
    public async Task CopyFloorAppend_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);

        // FloorService から階複写 API を呼び出し
        var result = await service.CopyFloorAppend(30, 4, copyRooms: true, renumberRooms: false);

        // copy-floor-append へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MFloors/copy-floor-append", request.RequestUri!.AbsoluteUri);
        Assert.Contains("sourceFloorId=30", request.RequestUri.Query);
        Assert.Contains("newFloorNumber=4", request.RequestUri.Query);
        Assert.Contains("copyRooms=True", request.RequestUri.Query);
        Assert.Contains("renumberRooms=False", request.RequestUri.Query);

        Assert.Equal(testCase.ExpectedSuccess, result);
    }

    /**
     * テストケースを使用し、階の前挿入複写を検証する（現行は append と同じパス）
     */
    [Theory]
    [MemberData(nameof(CopyFloorCases))]
    public async Task CopyFloorInsertBefore_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);

        // FloorService から階前挿入複写 API を呼び出し
        var result = await service.CopyFloorInsertBefore(
            buildingId: 20,
            sourceFloorId: 30,
            newFloorNumber: 2,
            anchorFloorNumber: 1,
            copyRooms: true,
            renumberRooms: true);

        // 現行実装どおり copy-floor-append へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MFloors/copy-floor-append", request.RequestUri!.AbsoluteUri);
        Assert.Contains("buildingId=20", request.RequestUri.Query);
        Assert.Contains("anchorFloorNumber=1", request.RequestUri.Query);

        Assert.Equal(testCase.ExpectedSuccess, result);
    }

    /**
     * テストケースを使用し、階削除を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteFloorCases))]
    public async Task DeleteFloor_uses_shared_cases(FloorServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorService(ctx.Api);

        // FloorService から階削除 API を呼び出し
        var result = await service.DeleteFloor(30);

        // delete-floor へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MFloors/delete-floor", request.RequestUri!.AbsoluteUri);
        Assert.Contains("floorId=30", request.RequestUri.Query);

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
