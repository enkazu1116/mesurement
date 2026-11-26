using System.Net;
using System.Text.Json;
using MeasurementApp.Models;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class SiteServiceTests
{
    public static IEnumerable<object[]> GetSitesCases =>
        SiteServiceCases.GetSitesCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> AddSiteCases =>
        SiteServiceCases.AddSiteCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditSiteCases =>
        SiteServiceCases.EditSiteCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> DeleteSiteCases =>
        SiteServiceCases.DeleteSiteCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、現場一覧取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetSitesCases))]
    public async Task GetSites_uses_shared_cases(SiteServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new SiteService(ctx.Api);

        // SiteService から現場一覧 API を呼び出し
        var result = await service.GetSites(1);

        // sites-customer へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/MSites/sites-customer", request.RequestUri!.AbsoluteUri);
        Assert.Contains("customerId=1", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Single(result!);
            Assert.Equal("現場A", result![0].Name);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、現場追加を検証する
     */
    [Theory]
    [MemberData(nameof(AddSiteCases))]
    public async Task AddSite_uses_shared_cases(SiteServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new SiteService(ctx.Api);

        // SiteService から現場追加 API を呼び出し
        var result = await service.AddSite(1, "S001", "現場A");

        // add-site へ POST していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("/MSites/add-site", request.RequestUri!.AbsoluteUri);
        Assert.Contains("customerId=1", request.RequestUri.Query);
        Assert.Contains("siteCode=S001", request.RequestUri.Query);
        Assert.Contains("siteName=", request.RequestUri.Query);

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
     * テストケースを使用し、現場編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditSiteCases))]
    public async Task EditSite_uses_shared_cases(SiteServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new SiteService(ctx.Api);
        var model = new SiteViewModel { Id = 10, Code = "S001", Name = "現場B", Complete = false };

        // SiteService から現場編集 API を呼び出し
        var result = await service.EditSite(model);

        // edit-site へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/MSites/edit-site", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(10, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("現場B", body.RootElement.GetProperty("name").GetString());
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
     * テストケースを使用し、現場削除を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteSiteCases))]
    public async Task DeleteSite_uses_shared_cases(SiteServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new SiteService(ctx.Api);

        // SiteService から現場削除 API を呼び出し
        var result = await service.DeleteSite(10);

        // delete-site へ PUT していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Contains("/MSites/delete-site", request.RequestUri!.AbsoluteUri);
        Assert.Contains("id=10", request.RequestUri.Query);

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
