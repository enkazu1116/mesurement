using System.Diagnostics.Metrics;

namespace MeasurementApp.Observability;

public sealed record BusinessMetricEventRequest(
    string EventType,
    double? DurationSeconds = null,
    bool AutoCalcUsed = false,
    bool OfflineRecovered = false,
    int? Count = null);

public sealed record BusinessMetricsSummary(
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

/// <summary>
/// 計測業務の改善効果を定量的に可視化するための OpenTelemetry カスタムメトリクス収集・集計器。
/// </summary>
public sealed class BusinessMetricsRecorder : IDisposable
{
    public const string MeterName = "MeasurementApp.Business";

    /// <summary>
    /// 改善前（手入力＋Blazor Server 往復前提）の1窓あたり基準採寸時間（秒）。
    /// </summary>
    public const double DefaultBaselineSecondsPerWindow = 180.0;

    private readonly Meter _meter;
    private readonly Counter<long> _windowSavedCounter;
    private readonly Histogram<double> _windowDurationHistogram;
    private readonly Counter<long> _autoCalcCounter;
    private readonly Counter<long> _offlineDraftSavedCounter;
    private readonly Counter<long> _offlineDraftSyncedCounter;
    private readonly Counter<long> _validationWarningCounter;

    private readonly object _gate = new();
    private long _totalWindowsSaved;
    private long _windowsSavedWithAutoCalc;
    private double _totalDurationSeconds;
    private long _durationSamples;
    private long _autoCalcApplied;
    private long _offlineDraftsSaved;
    private long _offlineDraftsSynced;
    private long _validationWarningsCaught;
    private DateTimeOffset _updatedAtUtc = DateTimeOffset.UtcNow;

    public BusinessMetricsRecorder()
    {
        _meter = new Meter(MeterName, "1.0.0");
        _windowSavedCounter = _meter.CreateCounter<long>(
            "measurement.window.saved",
            unit: "{window}",
            description: "保存された窓採寸レコード数");
        _windowDurationHistogram = _meter.CreateHistogram<double>(
            "measurement.window.duration_seconds",
            unit: "s",
            description: "1窓あたりの採寸所要時間（秒）");
        _autoCalcCounter = _meter.CreateCounter<long>(
            "measurement.autocalc.applied",
            unit: "{operation}",
            description: "枠高・内部高・外部高・チリ自動計算の実行回数");
        _offlineDraftSavedCounter = _meter.CreateCounter<long>(
            "measurement.offline_draft.saved",
            unit: "{draft}",
            description: "オフライン時に端末へ自動退避された下書き数");
        _offlineDraftSyncedCounter = _meter.CreateCounter<long>(
            "measurement.offline_draft.synced",
            unit: "{draft}",
            description: "オンライン復帰後にサーバーへ同期された下書き数");
        _validationWarningCounter = _meter.CreateCounter<long>(
            "measurement.validation.warning",
            unit: "{warning}",
            description: "保存前に検知された寸法歪み・高さ不整合の件数");
    }

    public bool Record(BusinessMetricEventRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var increment = Math.Max(1, request.Count ?? 1);

        lock (_gate)
        {
            switch (request.EventType)
            {
                case "window_saved":
                    _totalWindowsSaved += increment;
                    if (request.AutoCalcUsed)
                    {
                        _windowsSavedWithAutoCalc += increment;
                    }

                    _windowSavedCounter.Add(
                        increment,
                        new KeyValuePair<string, object?>("auto_calc_used", request.AutoCalcUsed),
                        new KeyValuePair<string, object?>("offline_recovered", request.OfflineRecovered));

                    if (request.DurationSeconds is >= 0 and <= 3600)
                    {
                        _totalDurationSeconds += request.DurationSeconds.Value;
                        _durationSamples++;
                        _windowDurationHistogram.Record(request.DurationSeconds.Value);
                    }

                    break;

                case "auto_calc_applied":
                    _autoCalcApplied += increment;
                    _autoCalcCounter.Add(increment);
                    break;

                case "offline_draft_saved":
                    _offlineDraftsSaved += increment;
                    _offlineDraftSavedCounter.Add(increment);
                    break;

                case "offline_draft_synced":
                    _offlineDraftsSynced += increment;
                    _offlineDraftSyncedCounter.Add(increment);
                    break;

                case "validation_warning":
                    _validationWarningsCaught += increment;
                    _validationWarningCounter.Add(increment);
                    break;

                default:
                    return false;
            }

            _updatedAtUtc = DateTimeOffset.UtcNow;
            return true;
        }
    }

    public BusinessMetricsSummary GetSummary(double baselineDurationSeconds = DefaultBaselineSecondsPerWindow)
    {
        lock (_gate)
        {
            var avgDuration = _durationSamples == 0
                ? 0.0
                : Math.Round(_totalDurationSeconds / _durationSamples, 1, MidpointRounding.AwayFromZero);

            var timeReduction = _durationSamples == 0 || baselineDurationSeconds <= 0
                ? 0.0
                : Math.Round((1.0 - (avgDuration / baselineDurationSeconds)) * 100.0, 1, MidpointRounding.AwayFromZero);

            var autoCalcAdoption = _totalWindowsSaved == 0
                ? 0.0
                : Math.Round((double)_windowsSavedWithAutoCalc / _totalWindowsSaved * 100.0, 1, MidpointRounding.AwayFromZero);

            return new BusinessMetricsSummary(
                TotalWindowsSaved: _totalWindowsSaved,
                AverageDurationSeconds: avgDuration,
                BaselineDurationSeconds: baselineDurationSeconds,
                TimeReductionPercent: timeReduction,
                AutoCalcAppliedCount: _autoCalcApplied,
                AutoCalcAdoptionPercent: autoCalcAdoption,
                OfflineDraftsSaved: _offlineDraftsSaved,
                OfflineDraftsSynced: _offlineDraftsSynced,
                ValidationWarningsCaught: _validationWarningsCaught,
                UpdatedAtUtc: _updatedAtUtc);
        }
    }

    public void Dispose() => _meter.Dispose();
}
