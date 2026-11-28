using System.Net;
using System.Net.Http.Headers;

namespace MeasurementApp.Server.Tests;

public sealed class BearerAuthHandlerTests
{
    /**
     * トークンがある場合は Authorization ヘッダを付与する
     */
    [Fact]
    public async Task SendAsync_adds_bearer_header_when_token_exists()
    {
        var tokens = new TokenStore();
        tokens.Set("worker-jwt");
        var inner = new CaptureHandler();
        var handler = new BearerAuthHandler(tokens) { InnerHandler = inner };
        using var client = new HttpClient(handler);

        // BearerAuthHandler 経由で API を呼び出し
        using var response = await client.GetAsync("http://localhost/api/ping");

        // Authorization ヘッダを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(inner.LastRequest);
        Assert.Equal(
            new AuthenticationHeaderValue("Bearer", "worker-jwt"),
            inner.LastRequest!.Headers.Authorization);
    }

    /**
     * トークンが無い場合は Authorization ヘッダを付けない
     */
    [Fact]
    public async Task SendAsync_skips_bearer_header_when_token_missing()
    {
        var tokens = new TokenStore();
        var inner = new CaptureHandler();
        var handler = new BearerAuthHandler(tokens) { InnerHandler = inner };
        using var client = new HttpClient(handler);

        // BearerAuthHandler 経由で API を呼び出し
        using var response = await client.GetAsync("http://localhost/api/ping");

        // ヘッダ未設定を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.LastRequest!.Headers.Authorization);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
