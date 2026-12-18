using System.Net.Http.Json;

namespace MeasurementApp.Features.Metrics;

public sealed record BusinessMetricsSummaryDto(
    long TotalWindowsSaved,
    double AverageDurationSeconds,
    double BaselineDurationSeconds,
    double TimeReductionPercent,
    long AutoCalcAppliedCount,
    double AutoCalcAdoptionPercent,
    long OfflineDraftsSaved,
    long OfflineDraftsSynced,
    long ValidationWarningsCaught,
    DateTimeOffset UpdatedAtUtc);

public sealed record BusinessMetricEventPayload(
    string EventType,
    double? DurationSeconds = null,
    bool AutoCalcUsed = false,
    bool OfflineRecovered = false,
    int? Count = null);

/// <summary>
/// WASM クライアントから BFF (/bff/metrics/*) へ業務改善メトリクスを送信・取得するクライアント。
/// 通信失敗時も採寸業務を妨げないよう安全に握りつぶす（オフライン耐性）。
/// </summary>
public sealed class BusinessMetricsClient
{
    private readonly HttpClient _http;

    public BusinessMetricsClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task RecordWindowSavedAsync(
        double durationSeconds,
        bool autoCalcUsed,
        bool offlineRecovered = false,
        CancellationToken ct = default)
    {
        await TryPostAsync(
            new BusinessMetricEventPayload("window_saved", durationSeconds, autoCalcUsed, offlineRecovered),
            ct);
    }

    public Task RecordAutoCalcAppliedAsync(CancellationToken ct = default)
        => TryPostAsync(new BusinessMetricEventPayload("auto_calc_applied"), ct);

    public Task RecordOfflineDraftSavedAsync(CancellationToken ct = default)
        => TryPostAsync(new BusinessMetricEventPayload("offline_draft_saved"), ct);

    public Task RecordOfflineDraftSyncedAsync(int count = 1, CancellationToken ct = default)
        => TryPostAsync(new BusinessMetricEventPayload("offline_draft_synced", Count: count), ct);

    public Task RecordValidationWarningAsync(int count = 1, CancellationToken ct = default)
        => TryPostAsync(new BusinessMetricEventPayload("validation_warning", Count: count), ct);

    public async Task<BusinessMetricsSummaryDto?> GetSummaryAsync(CancellationToken ct = default)
    {
        try
        {
            return await _http.GetFromJsonAsync<BusinessMetricsSummaryDto>("bff/metrics/summary", ct);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task TryPostAsync(BusinessMetricEventPayload payload, CancellationToken ct)
    {
        try
        {
            await _http.PostAsJsonAsync("bff/metrics/events", payload, ct);
        }
        catch (Exception)
        {
            // メトリクス送信失敗で採寸操作をブロックしない
        }
    }
}
