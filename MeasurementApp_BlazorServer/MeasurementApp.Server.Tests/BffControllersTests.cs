using System.Net;
using System.Net.Http.Headers;
using System.Text;
using MeasurementApp.Controllers;
using MeasurementApp.Features.Metrics;
using MeasurementApp.Observability;
using MeasurementApp.Server.Controllers;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace MeasurementApp.Server.Tests;

public sealed class BffControllersTests
{
    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;
        public StubHttpClientFactory(HttpClient client) => _client = client;
        public HttpClient CreateClient(string name) => _client;
    }

    private static GoogleIdTokenProvider CreateIdTokenProvider()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost:5000/api/",
            })
            .Build();
        return new GoogleIdTokenProvider(config);
    }

    [Fact]
    public async Task BffApiProxy_ForwardsGetQueryIapHeaderAndResponseHeaders()
    {
        var handler = new RecordingHttpMessageHandler(_ =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":10,"name":"Site A"}""", Encoding.UTF8, "application/json"),
            };
            resp.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline") { FileName = "site.json" };
            return resp;
        });

        using var upstreamClient = new HttpClient(handler) { BaseAddress = new Uri("http://backend.local/api/") };
        var controller = new BffApiProxyController(new StubHttpClientFactory(upstreamClient), CreateIdTokenProvider());

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Request.QueryString = new QueryString("?siteId=10&active=true");
        httpContext.Request.Headers[IapAssertionStore.HeaderName] = "iap-jwt-token-xyz";
        httpContext.Response.Body = new MemoryStream();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await controller.ProxyAsync("MSites/get-site", CancellationToken.None);

        var forwarded = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, forwarded.Method);
        Assert.Equal("http://backend.local/api/MSites/get-site?siteId=10&active=true", forwarded.RequestUri?.AbsoluteUri);
        Assert.True(forwarded.Headers.TryGetValues(IapAssertionStore.HeaderName, out var iapValues));
        Assert.Equal("iap-jwt-token-xyz", Assert.Single(iapValues));

        Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        Assert.Contains("application/json", httpContext.Response.ContentType, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("site.json", httpContext.Response.Headers["Content-Disposition"].ToString(), StringComparison.Ordinal);

        httpContext.Response.Body.Position = 0;
        var body = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
        Assert.Contains("Site A", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BffApiProxy_ForwardsPostJsonBodyAndUpstreamErrorStatus()
    {
        string? capturedBody = null;
        var handler = new RecordingHttpMessageHandler(req =>
        {
            capturedBody = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
            {
                Content = new StringContent("""{"error":"validation failed"}""", Encoding.UTF8, "application/json"),
            };
        });

        using var upstreamClient = new HttpClient(handler) { BaseAddress = new Uri("http://backend.local/api/") };
        var controller = new BffApiProxyController(new StubHttpClientFactory(upstreamClient), CreateIdTokenProvider());

        var payloadBytes = Encoding.UTF8.GetBytes("""{"w1":1200}""");
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.ContentLength = payloadBytes.Length;
        httpContext.Request.Body = new MemoryStream(payloadBytes);
        httpContext.Response.Body = new MemoryStream();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await controller.ProxyAsync("WindowDetail/edit", CancellationToken.None);

        Assert.Equal("""{"w1":1200}""", capturedBody);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, httpContext.Response.StatusCode);

        httpContext.Response.Body.Position = 0;
        var body = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
        Assert.Contains("validation failed", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../secrets")]
    [InlineData("https://evil.example/steal")]
    [InlineData("/absolute/path")]
    public async Task BffApiProxy_RejectsTraversalAndAbsoluteUrlInjection(string maliciousPath)
    {
        var handler = RecordingHttpMessageHandler.Json(HttpStatusCode.OK, "{}");
        using var upstreamClient = new HttpClient(handler) { BaseAddress = new Uri("http://backend.local/api/") };
        var controller = new BffApiProxyController(new StubHttpClientFactory(upstreamClient), CreateIdTokenProvider());

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Response.Body = new MemoryStream();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await controller.ProxyAsync(maliciousPath, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void BffAuth_ReturnsUnauthorizedWhenIapHeaderMissingOrWhitespace()
    {
        var controller = new BffAuthController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        Assert.IsType<UnauthorizedResult>(controller.GetSession());

        controller.HttpContext.Request.Headers[IapAssertionStore.HeaderName] = "   ";
        Assert.IsType<UnauthorizedResult>(controller.GetSession());
    }

    [Fact]
    public void BffAuth_ReturnsOkWhenIapHeaderPresent()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers[IapAssertionStore.HeaderName] = "valid-iap-jwt";
        var controller = new BffAuthController
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
        };

        var result = Assert.IsType<OkObjectResult>(controller.GetSession());
        Assert.NotNull(result.Value);
    }

    [Fact]
    public void BffMetrics_RecordsAndAggregatesBusinessImprovementKpis()
    {
        using var recorder = new BusinessMetricsRecorder();
        var controller = new BffMetricsController(recorder);

        Assert.IsType<BadRequestObjectResult>(controller.RecordEvent(null));
        Assert.IsType<BadRequestObjectResult>(controller.RecordEvent(new BusinessMetricEventRequest("unknown_event")));

        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("window_saved", DurationSeconds: 90, AutoCalcUsed: true)));
        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("window_saved", DurationSeconds: 120, AutoCalcUsed: false)));
        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("auto_calc_applied", Count: 3)));
        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("offline_draft_saved", Count: 2)));
        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("offline_draft_synced", Count: 2)));
        Assert.IsType<AcceptedResult>(controller.RecordEvent(new BusinessMetricEventRequest("validation_warning", Count: 4)));

        var summaryResult = Assert.IsType<OkObjectResult>(controller.GetSummary().Result);
        var summary = Assert.IsType<BusinessMetricsSummary>(summaryResult.Value);

        Assert.Equal(2, summary.TotalWindowsSaved);
        Assert.Equal(105.0, summary.AverageDurationSeconds);
        Assert.Equal(41.7, summary.TimeReductionPercent);
        Assert.Equal(3, summary.AutoCalcAppliedCount);
        Assert.Equal(50.0, summary.AutoCalcAdoptionPercent);
        Assert.Equal(2, summary.OfflineDraftsSaved);
        Assert.Equal(2, summary.OfflineDraftsSynced);
        Assert.Equal(4, summary.ValidationWarningsCaught);
    }

    [Fact]
    public async Task BusinessMetricsClient_DoesNotThrowWhenBffIsUnreachable()
    {
        var handler = new RecordingHttpMessageHandler(_ => throw new HttpRequestException("offline"));
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var client = new BusinessMetricsClient(http);

        await client.RecordWindowSavedAsync(85.0, autoCalcUsed: true);
        var summary = await client.GetSummaryAsync();

        Assert.Null(summary);
    }
}
