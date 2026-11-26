using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class FloorPlanTemplateServiceTests
{
    public static IEnumerable<object[]> GetTemplatesCases =>
        FloorPlanTemplateServiceCases.GetTemplatesCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> GetTemplateCases =>
        FloorPlanTemplateServiceCases.GetTemplateCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddTemplateCases =>
        FloorPlanTemplateServiceCases.AddTemplateCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditTemplateCases =>
        FloorPlanTemplateServiceCases.EditTemplateCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> DeleteTemplateCases =>
        FloorPlanTemplateServiceCases.DeleteTemplateCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、間取りテンプレート一覧取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetTemplatesCases))]
    public async Task GetFloorPlanTemplates_uses_shared_cases(FloorPlanTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanTemplateService(ctx.Api);

        // FloorPlanTemplateService からテンプレート一覧 API を呼び出し
        var result = await service.GetFloorPlanTemplates();

        // floorplan-templates へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.EndsWith("/MFloorPlanTemplates/floorplan-templates", request.RequestUri!.AbsoluteUri);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Single(result!);
            Assert.Equal("テンプレ", result![0].Name);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、間取りテンプレート単体取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetTemplateCases))]
    public async Task GetFloorPlanTemplate_uses_shared_cases(FloorPlanTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanTemplateService(ctx.Api);

        // FloorPlanTemplateService からテンプレート取得 API を呼び出し
        var result = await service.GetFloorPlanTemplate(50);

        // floorplan-template へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MFloorPlanTemplates/floorplan-template", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=50", request.RequestUri.Query);

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(50, result!.Id);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、間取りテンプレート追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddTemplateCases))]
    public async Task AddFloorPlanTemplate_uses_shared_cases(FloorPlanTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanTemplateService(ctx.Api);
        var model = new FloorPlanViewModel
        {
            Id = 0,
            Name = "新規テンプレ",
            InsertUser = "should-clear",
            UpdateUser = "should-clear"
        };

        // FloorPlanTemplateService からテンプレート追加 API を呼び出し
        var result = await service.AddFloorPlanTemplate(model);

        // add-floorplantemplate へ POST し、ユーザー項目が空文字になることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.EndsWith("/MFloorPlanTemplates/add-floorplantemplate", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal("新規テンプレ", body.RootElement.GetProperty("name").GetString());
            Assert.Equal("", body.RootElement.GetProperty("insertUser").GetString());
            Assert.Equal("", body.RootElement.GetProperty("updateUser").GetString());
        }

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(50, result!.Id);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、間取りテンプレート編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditTemplateCases))]
    public async Task EditFloorPlanTemplate_uses_shared_cases(FloorPlanTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanTemplateService(ctx.Api);
        var model = new FloorPlanViewModel
        {
            Id = 50,
            Name = "編集テンプレ",
            InsertUser = "u",
            UpdateUser = "u"
        };

        // FloorPlanTemplateService からテンプレート編集 API を呼び出し
        var result = await service.EditFloorPlanTemplate(model);

        // edit-floorplantemplate へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MFloorPlanTemplates/edit-floorplantemplate", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal("編集テンプレ", body.RootElement.GetProperty("name").GetString());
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
     * テストケースを使用し、間取りテンプレート削除を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteTemplateCases))]
    public async Task DeleteFloorPlanTemplate_uses_shared_cases(FloorPlanTemplateServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new FloorPlanTemplateService(ctx.Api);

        // FloorPlanTemplateService からテンプレート削除 API を呼び出し
        var result = await service.DeleteFloorPlanTemplate(50);

        // delete-floorplantemplate へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MFloorPlanTemplates/delete-floorplantemplate", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=50", request.RequestUri.Query);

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
