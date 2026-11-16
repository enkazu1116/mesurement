namespace MeasurementSystemAPI.Tests;

/**
 * 窓番号テンプレートの追加と配置情報を検証するテストケース
 */
public sealed record WindowNumberTemplateApiCase(
    string Id,
    int WindowNumber,
    int EdgeType,
    int PositionIndex,
    int ExpectedCellRow,
    int ExpectedCellCol
);

public static class WindowNumberTemplateApiCases
{
    /**
     * 窓番号テンプレートの追加で利用する正常系・境界値テストケース
     */
    public static readonly WindowNumberTemplateApiCase[] AddWindowNumberTemplate =
    [
        new("top-edge-position", 1, 1, 3, 1, 3),
        new("right-edge-position", 2, 2, 4, 4, 5),
        new("zero-values-use-default-position", 3, 0, 0, 1, 1)
    ];
}
