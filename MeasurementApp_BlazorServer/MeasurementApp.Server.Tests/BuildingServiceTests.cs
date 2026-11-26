using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class BuildingServiceTests
{
    public static IEnumerable<object[]> GetBuildingsCases =>
        BuildingServiceCases.GetBuildingsCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddBuildingCases =>
        BuildingServiceCases.AddBuildingCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditBuildingCases =>
        BuildingServiceCases.EditBuildingCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> CopyBuildingCases =>
        BuildingServiceCases.CopyBuildingCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> DeleteBuildingCases =>
        BuildingServiceCases.DeleteBuildingCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、棟一覧取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetBuildingsCases))]
    public async Task GetBuildings_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);

        // BuildingService から棟一覧 API を呼び出し
        var result = await service.GetBuildings(10);

        // buildings-site へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MBuildings/buildings-site", request.RequestUri!.AbsoluteUri);
        Assert.Contains("siteId=10", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Single(result!);
            Assert.Equal(1, result![0].BuildingNumber);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、棟追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddBuildingCases))]
    public async Task AddBuilding_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);

        // BuildingService から棟追加 API を呼び出し
        var result = await service.AddBuilding(10, 2, "2棟");

        // add-building へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MBuildings/add-building", request.RequestUri!.AbsoluteUri);
        Assert.Contains("siteId=10", request.RequestUri.Query);
        Assert.Contains("buildingNumber=2", request.RequestUri.Query);
        Assert.Contains("buildingName=", request.RequestUri.Query);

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
     * テストケースを使用し、棟編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditBuildingCases))]
    public async Task EditBuilding_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);
        var model = new BuildingViewModel { Id = 20, BuildingNumber = 1, BuildingName = "本棟" };

        // BuildingService から棟編集 API を呼び出し
        var result = await service.EditBuilding(model);

        // edit-building へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MBuildings/edit-building", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(20, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("本棟", body.RootElement.GetProperty("buildingName").GetString());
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
     * テストケースを使用し、棟の末尾複写を検証する
     */
    [Theory]
    [MemberData(nameof(CopyBuildingCases))]
    public async Task CopyBuildingAppend_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);

        // BuildingService から棟複写 API を呼び出し
        var result = await service.CopyBuildingAppend(20, 3, "3棟");

        // copy-building-append へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MBuildings/copy-building-append", request.RequestUri!.AbsoluteUri);
        Assert.Contains("sourceBuildingId=20", request.RequestUri.Query);
        Assert.Contains("newBuildingNumber=3", request.RequestUri.Query);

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
     * テストケースを使用し、棟の前挿入複写を検証する
     */
    [Theory]
    [MemberData(nameof(CopyBuildingCases))]
    public async Task CopyBuildingInsertBefore_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);

        // BuildingService から棟前挿入複写 API を呼び出し
        var result = await service.CopyBuildingInsertBefore(20, 2, 1, "挿入棟");

        // copy-building-insertbefore へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MBuildings/copy-building-insertbefore", request.RequestUri!.AbsoluteUri);
        Assert.Contains("anchorBuildingNumber=1", request.RequestUri.Query);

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
     * テストケースを使用し、棟削除を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteBuildingCases))]
    public async Task DeleteBuilding_uses_shared_cases(BuildingServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new BuildingService(ctx.Api);

        // BuildingService から棟削除 API を呼び出し
        var result = await service.DeleteBuilding(20);

        // delete-building へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MBuildings/delete-building", request.RequestUri!.AbsoluteUri);
        Assert.Contains("buildingId=20", request.RequestUri.Query);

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
