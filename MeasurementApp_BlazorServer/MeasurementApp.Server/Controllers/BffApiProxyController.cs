using System.Net.Http.Headers;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Mvc;

namespace MeasurementApp.Server.Controllers;

/// <summary>
/// WASM クライアントからの API 呼び出しをバックエンド WebAPI へ転送する BFF プロキシ。
/// Cloud Run invoker 用 ID トークンと IAP アサーションをサーバー側で付与する。
/// </summary>
[ApiController]
[Route("bff/api")]
public sealed class BffApiProxyController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GoogleIdTokenProvider _idTokens;

    public BffApiProxyController(
        IHttpClientFactory httpClientFactory,
        GoogleIdTokenProvider idTokens)
    {
        _httpClientFactory = httpClientFactory;
        _idTokens = idTokens;
    }

    [HttpGet("{**path}")]
    [HttpPost("{**path}")]
    [HttpPut("{**path}")]
    [HttpPatch("{**path}")]
    [HttpDelete("{**path}")]
    public async Task ProxyAsync(string? path, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(path) &&
            (path.Contains("..", StringComparison.Ordinal) ||
             path.Contains("://", StringComparison.Ordinal) ||
             path.StartsWith('/') ||
             path.StartsWith('\\')))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsJsonAsync(new { error = "Invalid proxy path." }, ct);
            return;
        }

        var client = _httpClientFactory.CreateClient("Api");
        var targetUri = string.IsNullOrEmpty(path) ? string.Empty : path;
        if (Request.QueryString.HasValue)
        {
            targetUri += Request.QueryString.Value;
        }

        using var upstreamRequest = new HttpRequestMessage(new HttpMethod(Request.Method), targetUri);

        if (Request.ContentLength > 0 || Request.Headers.ContainsKey("Transfer-Encoding"))
        {
            var streamContent = new StreamContent(Request.Body);
            if (!string.IsNullOrWhiteSpace(Request.ContentType))
            {
                streamContent.Headers.TryAddWithoutValidation("Content-Type", Request.ContentType);
            }
            upstreamRequest.Content = streamContent;
        }

        var googleToken = _idTokens.GetIdToken();
        if (!string.IsNullOrWhiteSpace(googleToken))
        {
            upstreamRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", googleToken);
        }

        if (Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var iapValues))
        {
            var jwt = iapValues.ToString();
            if (!string.IsNullOrWhiteSpace(jwt))
            {
                upstreamRequest.Headers.TryAddWithoutValidation(IapAssertionStore.HeaderName, jwt);
            }
        }

        using var upstreamResponse = await client.SendAsync(
            upstreamRequest,
            HttpCompletionOption.ResponseHeadersRead,
            ct);

        Response.StatusCode = (int)upstreamResponse.StatusCode;

        if (upstreamResponse.Content.Headers.ContentType is { } contentType)
        {
            Response.ContentType = contentType.ToString();
        }

        if (upstreamResponse.Content.Headers.ContentDisposition is { } disposition)
        {
            Response.Headers["Content-Disposition"] = disposition.ToString();
        }

        await using var responseStream = await upstreamResponse.Content.ReadAsStreamAsync(ct);
        await responseStream.CopyToAsync(Response.Body, ct);
    }
}
