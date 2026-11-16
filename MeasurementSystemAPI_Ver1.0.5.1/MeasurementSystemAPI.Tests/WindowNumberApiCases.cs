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
}
