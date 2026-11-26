using System.Net;
using System.Text.Json;
using MeasurementApp.Models.Dto;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class WindowDetailServiceTests
{
    public static IEnumerable<object[]> GetWindowDetailCases =>
        WindowDetailServiceCases.GetWindowDetailCases.Select(c => new object[] { c });

    public static IEnumerable<object[]> EditWindowDetailCases =>
        WindowDetailServiceCases.EditWindowDetailCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、窓詳細取得を検証する
     */
    [Theory]
    [MemberData(nameof(GetWindowDetailCases))]
    public async Task GetWindowDetail_uses_shared_cases(WindowDetailServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowDetailService(ctx.Api);

        // WindowDetailService から窓詳細取得 API を呼び出し
        var result = await service.GetWindowDetail(60);

        // getwindowdetail へ GET していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Contains("/WindowDetail/getwindowdetail", request.RequestUri!.AbsoluteUri);
        Assert.Contains("windowNumberId=60", request.RequestUri.Query);
        ctx.AssertBearer();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal(70, result!.Id);
            Assert.Equal(60, result.WindowNumberId);
        }
        else
        {
            Assert.Null(result);
        }
    }

    /**
     * テストケースを使用し、窓詳細編集を検証する
     */
    [Theory]
    [MemberData(nameof(EditWindowDetailCases))]
    public async Task EditWindowDetail_uses_shared_cases(WindowDetailServiceCase testCase)
    {
        using var ctx = ServiceTestContext.Create(
            (HttpStatusCode)testCase.ResponseStatus,
            testCase.ResponseBody);
        var service = new WindowDetailService(ctx.Api);
        var model = new WindowDetailDto
        {
            Id = 70,
            WindowNumberId = 60,
            WindowNumber = 1,
            Manufacturer = "メーカーA",
            UpdateUser = "tester"
        };

        // WindowDetailService から窓詳細編集 API を呼び出し
        var result = await service.EditWindowDetail(model);

        // edit-windowdetail へ PUT JSON していることを検証
        var request = Assert.Single(ctx.Handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.EndsWith("/WindowDetail/edit-windowdetail", request.RequestUri!.AbsoluteUri);
        using (var body = JsonDocument.Parse(ctx.Handler.RequestBodies[0]))
        {
            Assert.Equal(70, body.RootElement.GetProperty("id").GetInt32());
            Assert.Equal("メーカーA", body.RootElement.GetProperty("manufacturer").GetString());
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
