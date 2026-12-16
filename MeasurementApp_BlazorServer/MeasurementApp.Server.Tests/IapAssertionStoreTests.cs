using System.Net;
using MeasurementApp.Server.Controllers;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace MeasurementApp.Server.Tests;

public sealed class IapAssertionStoreTests
{
    private static GoogleIdTokenProvider CreateIdTokenProvider()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost/api/",
            })
            .Build();
        return new GoogleIdTokenProvider(config);
    }

    /**
     * BFF プロキシが受信した IAP ヘッダを上流 API リクエストへ転送する
     */
    [Fact]
    public async Task BffProxy_forwards_iap_assertion_header()
    {
        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK));
        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var proxy = new BffApiProxyController(
            new SingleClientFactory(http),
            CreateIdTokenProvider());

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Request.Headers[IapAssertionStore.HeaderName] = "forward-me-iap-jwt";
        httpContext.Response.Body = new MemoryStream();
        proxy.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await proxy.ProxyAsync("MCustomers", CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.True(request.Headers.TryGetValues(IapAssertionStore.HeaderName, out var values));
        Assert.Equal("forward-me-iap-jwt", Assert.Single(values!));
        // ローカルではメタデータが無いので Google ID トークンは付かない
        Assert.Null(request.Headers.Authorization);
    }

    /**
     * アサーションが無いときは IAP ヘッダを付けない
     */
    [Fact]
    public async Task BffProxy_without_assertion_skips_header()
    {
        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK));
        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var proxy = new BffApiProxyController(
            new SingleClientFactory(http),
            CreateIdTokenProvider());

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Response.Body = new MemoryStream();
        proxy.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await proxy.ProxyAsync("MCustomers", CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.False(request.Headers.Contains(IapAssertionStore.HeaderName));
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }
}
