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

    /**
     * 窓詳細編集で使用する更新値と対象IDのケース
     */
    public static readonly WindowDetailEditApiCase[] EditWindowDetail =
    [
        new("edit-existing-detail", 1, "更新メーカー", "MODEL-02", 456.75, 204),
        new("edit-missing-detail", 999, "未登録", "MODEL-X", 0, 404)
    ];

    /**
     * 窓詳細削除の対象IDと現在の応答・DB状態を保持するケース
     */
    public static readonly WindowDetailDeleteApiCase[] DeleteWindowDetail =
    [
        new("delete-existing-detail", 1, 200),
        new("delete-missing-detail", 999, 200)
    ];
}

/**
 * 窓詳細編集APIで使用するケース
 */
public sealed record WindowDetailEditApiCase(
    string Id,
    int DetailId,
    string Manufacturer,
    string ModelNumber,
    double FrameEstimate,
    int ExpectedStatus
);

/**
 * 窓詳細削除APIの現状を記録するケース
 */
public sealed record WindowDetailDeleteApiCase(
    string Id,
    int DetailId,
    int ExpectedStatus
);
