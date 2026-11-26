using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class FloorPlanServiceTests
{
    public static IEnumerable<object[]> GetFloorPlansCases =>
        FloorPlanServiceCases.GetFloorPlansCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditFloorPlanCases =>
        FloorPlanServiceCases.EditFloorPlanCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、間取り取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetFloorPlansCases))]
    public async Task GetFloorPlans_uses_shared_cases(FloorPlanServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanService(ctx.Api);

        // FloorPlanService から間取り取得 API を呼び出し
        var result = await service.GetFloorPlans(40);

        // floorplans-room へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MFloorPlan/floorplans-room", request.RequestUri!.AbsoluteUri);
        Assert.Contains("roomId=40", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(50, result!.Id);
            Assert.Equal(40, result.RoomId);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、間取り編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditFloorPlanCases))]
    public async Task EditWindowNumber_uses_shared_cases(FloorPlanServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanService(ctx.Api);
        var model = new FloorPlanViewModel
        {
            Id = 50,
            RoomId = 40,
            Name = "更新間取り",
            InsertUser = "u",
            UpdateUser = "u"
        };

        // FloorPlanService から間取り編集 API を呼び出し（メソッド名は EditWindowNumber）
        var result = await service.EditWindowNumber(model);

        // edit-floorplan へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MFloorPlan/edit-floorplan", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(50, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("更新間取り", body.RootElement.GetProperty("name").GetString());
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
