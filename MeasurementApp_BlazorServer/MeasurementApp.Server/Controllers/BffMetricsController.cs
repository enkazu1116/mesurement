using MeasurementApp.Observability;
using Microsoft.AspNetCore.Mvc;

namespace MeasurementApp.Controllers;

/// <summary>
/// WASM クライアントから送信される業務改善メトリクスを受け取り、
/// OpenTelemetry へ記録しつつダッシュボード向け集計サマリーを返す BFF エンドポイント。
/// </summary>
[ApiController]
[Route("bff/metrics")]
public sealed class BffMetricsController : ControllerBase
{
    private readonly BusinessMetricsRecorder _recorder;

    public BffMetricsController(BusinessMetricsRecorder recorder)
    {
        _recorder = recorder;
    }

    [HttpPost("events")]
    public IActionResult RecordEvent([FromBody] BusinessMetricEventRequest? request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.EventType))
        {
            return BadRequest(new { error = "eventType is required." });
        }

        if (!_recorder.Record(request))
        {
            return BadRequest(new { error = $"Unsupported eventType: {request.EventType}" });
        }

        return Accepted();
    }

    [HttpGet("summary")]
    public ActionResult<BusinessMetricsSummary> GetSummary()
    {
        return Ok(_recorder.GetSummary());
    }
}
