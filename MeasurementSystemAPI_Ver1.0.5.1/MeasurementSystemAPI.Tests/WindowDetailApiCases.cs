namespace MeasurementSystemAPI.Tests;

/**
 * 窓詳細取得で使用する窓番号と詳細データを保持する
 */
public sealed record WindowDetailApiCase(
    string Id,
    int WindowNumber,
    string Manufacturer,
    string ModelNumber,
    double FrameEstimate
);

public static class WindowDetailApiCases
{
    /**
     * 窓詳細APIの正常系データ
     */
    public static readonly WindowDetailApiCase GetWindowDetail =
        new("existing-window-detail", 1, "テストメーカー", "MODEL-01", 123.5);
}
