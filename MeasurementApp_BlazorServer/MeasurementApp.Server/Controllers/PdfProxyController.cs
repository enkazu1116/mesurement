using System.Net.Http.Headers;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Mvc;

namespace MeasurementApp.Server.Controllers;

[ApiController]
[Route("proxy/pdf")]
public class PdfProxyController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GoogleIdTokenProvider _idTokens;

    public PdfProxyController(IHttpClientFactory httpClientFactory, GoogleIdTokenProvider idTokens)
    {
        _httpClientFactory = httpClientFactory;
        _idTokens = idTokens;
    }

    // 例: /proxy/pdf/floor/123
    [HttpGet("floor/{floorId:int}")]
    public async Task<IActionResult> GetFloorPdf(int floorId, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Api");

        // 既存WebAPI: GET /api/floor/{floorId}/pdf
        var apiPath = $"api/floor/{floorId}/pdf";

        using var req = new HttpRequestMessage(HttpMethod.Get, apiPath);
        var googleToken = _idTokens.GetIdToken();
        if (!string.IsNullOrWhiteSpace(googleToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", googleToken);
        }
        if (Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var iapValues)
            && !string.IsNullOrWhiteSpace(iapValues.ToString()))
        {
            req.Headers.TryAddWithoutValidation(IapAssertionStore.HeaderName, iapValues.ToString());
        }

        using var res = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

        if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
            return NotFound();

        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return Unauthorized();

        res.EnsureSuccessStatusCode();

        var contentType = res.Content.Headers.ContentType?.ToString() ?? "application/pdf";

        // ファイル名（APIがContent-Dispositionを返しているなら拾う）
        var fileName =
            res.Content.Headers.ContentDisposition?.FileNameStar ??
            res.Content.Headers.ContentDisposition?.FileName ??
            $"floor-{floorId}.pdf";

        fileName = fileName.Trim('"');

        var stream = await res.Content.ReadAsStreamAsync(ct);

        // ブラウザで開かせたいので inline 推奨
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";

        return File(stream, contentType);
    }
}
