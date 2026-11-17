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

    /**
     * 窓番号テンプレート更新・論理削除の入力ケースを保持する
     */
    public static readonly WindowNumberTemplateEditApiCase[] EditWindowNumberTemplate =
    [
        new("update-position", 1, 2, 4, 2, false, 200),
        new("soft-delete-template", 1, 1, 1, 1, true, 200),
        new("ignore-missing-template", 999, 4, 2, 2, false, 200),
        new("empty-update-list", 0, 0, 0, 0, false, 200)
    ];
}

/**
 * 窓番号テンプレート編集APIで使用するケース
 */
public sealed record WindowNumberTemplateEditApiCase(
    string Id,
    int WindowNumberTemplateId,
    int WindowNumber,
    int EdgeType,
    int PositionIndex,
    bool DeleteFlag,
    int ExpectedStatus
);
