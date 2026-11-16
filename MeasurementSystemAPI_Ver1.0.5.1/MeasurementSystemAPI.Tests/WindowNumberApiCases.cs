namespace MeasurementSystemAPI.Tests;

/**
 * 窓番号の追加と配置情報を検証するテストケース
 */
public sealed record WindowNumberApiCase(
    string Id,
    int WindowNumber,
    int EdgeType,
    int PositionIndex,
    int ExpectedCellRow,
    int ExpectedCellCol
);

/**
 * 窓番号編集で使用する要求値とDB上の期待値を保持する
 */
public sealed record WindowNumberEditApiCase(
    string Id,
    int TargetId,
    int WindowNumber,
    int EdgeType,
    int PositionIndex,
    bool CompleteFlag,
    bool DeleteFlag,
    int ExpectedCellRow,
    int ExpectedCellCol
);

public static class WindowNumberApiCases
{
    /**
     * 窓番号の追加で利用する正常系・境界値テストケース
     */
    public static readonly WindowNumberApiCase[] AddWindowNumber =
    [
        new("top-left-position", 1, 1, 1, 1, 1),
        new("left-bottom-position", 2, 4, 5, 5, 1),
        new("zero-values-use-default-position", 3, 0, 0, 1, 1)
    ];

    /**
     * 窓番号編集の更新・論理削除・存在しないIDの無視を検証する
     */
    public static readonly WindowNumberEditApiCase[] EditWindowNumber =
    [
        new("update-edge-position", 1, 8, 4, 3, true, false, 3, 1),
        new("soft-delete-window", 1, 9, 2, 4, false, true, 4, 5),
        new("ignore-missing-id", 999, 10, 1, 2, false, false, 1, 2)
    ];
}
