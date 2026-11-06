using Microsoft.AspNetCore.Mvc;

namespace MeasurementApp.Server.Controllers;

[ApiController]
[Route("proxy/pdf")]
public class PdfProxyController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public PdfProxyController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    // 例: /proxy/pdf/floor/123
    [HttpGet("floor/{floorId:int}")]
    public async Task<IActionResult> GetFloorPdf(int floorId, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Api"); // BearerAuthHandler 付き想定

        // 既存WebAPI: GET /api/floor/{floorId}/pdf
        var apiPath = $"api/floor/{floorId}/pdf";

        using var req = new HttpRequestMessage(HttpMethod.Get, apiPath);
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
