using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class WindowNumberTemplateServiceTests
{
    public static IEnumerable<object[]> GetCases =>
        WindowNumberTemplateServiceCases.GetCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddCases =>
        WindowNumberTemplateServiceCases.AddCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditCases =>
        WindowNumberTemplateServiceCases.EditCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、窓番テンプレート取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetCases))]
    public async Task GetWindowNumberTemplate_uses_shared_cases(WindowNumberTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberTemplateService(ctx.Api);

        // WindowNumberTemplateService から窓番テンプレート取得 API を呼び出し
        var result = await service.GetWindowNumberTemplate(60);

        // get-windownumbertemplate へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MWindowNumberTemplates/get-windownumbertemplate", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=60", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(60, result!.Id);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、窓番テンプレート追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddCases))]
    public async Task AddWindowNumberTemplate_uses_shared_cases(WindowNumberTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberTemplateService(ctx.Api);
        var models = new List<WindowNumberViewModel>
        {
            new() { Id = 0, FloorPlanId = 50, WindowNumber = 1, EdgeType = 1, PositionIndex = 1 }
        };

        // WindowNumberTemplateService から窓番テンプレート追加 API を呼び出し
        var result = await service.AddWindowNumberTemplate(models);

        // add-windownumbertemplate へ POST JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.EndsWith("/MWindowNumberTemplates/add-windownumbertemplate", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(JsonValueKind.Array, body.RootElement.ValueKind);
            Assert.Equal(50, body.RootElement[0].GetProperty("floorPlanId").GetInt32());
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
     * テストケースを使用し、窓番テンプレート編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditCases))]
    public async Task EditWindowNumberTemplate_uses_shared_cases(WindowNumberTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowNumberTemplateService(ctx.Api);
        var models = new List<WindowNumberViewModel>
        {
            new() { Id = 60, FloorPlanId = 50, WindowNumber = 3 }
        };

        // WindowNumberTemplateService から窓番テンプレート編集 API を呼び出し
        var result = await service.EditWindowNumberTemplate(models);

        // edit-windownumbertemplate へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MWindowNumberTemplates/edit-windownumbertemplate", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(3, body.RootElement[0].GetProperty("windowNumber").GetInt32());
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
