using System.Net;
using System.Text;
using MeasurementApp.Server.Controllers;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace MeasurementApp.Server.Tests;

/**
 * WASM → BFF → API 方向の IAP 転送 E2E（モック HTTP）
 */
public sealed class IapForwardingE2eTests
{
    /**
     * BFF 認証チェックと BFF API プロキシが IAP JWT をバックエンド API へ転送する
     */
    [Fact]
    public async Task E2E_bff_forwards_iap_jwt_and_skips_password_auth()
    {
        // 1. BFF セッション確認: IAP ヘッダあり → 200 OK
        var authController = new BffAuthController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        authController.HttpContext.Request.Headers[IapAssertionStore.HeaderName] = "e2e-iap-assertion-token";
        var authResult = Assert.IsType<OkObjectResult>(authController.GetSession());
        Assert.Equal(200, authResult.StatusCode);

        // 2. BFF セッション確認: IAP ヘッダなし → 401 Unauthorized
        var unauthController = new BffAuthController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        Assert.IsType<UnauthorizedResult>(unauthController.GetSession());

        // 3. BFF API プロキシ: IAP JWT を上流 API へ転送し、レスポンスをそのまま返す
        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """[{"id":100,"code":"C-E2E","name":"E2E顧客"}]""",
                    Encoding.UTF8,
                    "application/json")
            });
        using var upstreamHttp = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost/api/",
            })
            .Build();
        var proxy = new BffApiProxyController(
            new SingleClientFactory(upstreamHttp),
            new GoogleIdTokenProvider(config));

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Request.Headers[IapAssertionStore.HeaderName] = "e2e-iap-assertion-token";
        using var responseBuffer = new MemoryStream();
        httpContext.Response.Body = responseBuffer;
        proxy.ControllerContext = new ControllerContext { HttpContext = httpContext };

        await proxy.ProxyAsync("MCustomers", CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        var body = Encoding.UTF8.GetString(responseBuffer.ToArray());
        Assert.Contains("E2E顧客", body, StringComparison.Ordinal);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.EndsWith("/MCustomers", request.RequestUri!.AbsoluteUri);
        Assert.True(request.Headers.TryGetValues(IapAssertionStore.HeaderName, out var values));
        Assert.Equal("e2e-iap-assertion-token", Assert.Single(values!));

        // パスワード認証エンドポイントは呼ばない
        Assert.DoesNotContain(
            handler.Requests,
            r => r.RequestUri!.AbsoluteUri.Contains("Users/authenticate", StringComparison.Ordinal));
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }
}
