namespace MeasurementSystemAPI.Tests;

/**
 * 平面図テンプレート一覧の初期データを保持する
 */
public sealed record FloorPlanTemplateSeed(
    int Id,
    string Name,
    bool Deleted
);

public static class FloorPlanTemplateApiCases
{
    /**
     * 一覧取得で表示するデータと除外する削除済みデータ
     */
    public static readonly FloorPlanTemplateSeed[] ListFloorPlanTemplates =
    [
        new(1, "標準平面図", false),
        new(2, "削除済み平面図", true)
    ];

    /**
     * 平面図テンプレート追加の正常系と名称長境界値
     */
    public static readonly FloorPlanTemplateWriteApiCase[] AddFloorPlanTemplate =
    [
        new("add-with-disabled-cell", 0, "新規平面図", 4, 1, 200, 2, 3),
        new("boundary-name-max-32", 0, new string('図', 32), 4, 1, 200, 0, 0),
        new("boundary-name-over-32", 0, new string('図', 33), 4, 1, 400, 0, 0)
    ];

    /**
     * 平面図テンプレート編集の更新・未存在IDケース
     */
    public static readonly FloorPlanTemplateWriteApiCase[] EditFloorPlanTemplate =
    [
        new("replace-disabled-cells", 1, "編集後平面図", 3, 2, 200, 4, 5),
        new("edit-missing-id", 999, "対象なし", 3, 2, 404, 0, 0)
    ];

    /**
     * 平面図テンプレート削除ケース
     */
    public static readonly FloorPlanTemplateDeleteApiCase[] DeleteFloorPlanTemplate =
    [
        new("delete-existing-template", 1, 200),
        new("delete-missing-template", 999, 404)
    ];
}

/**
 * 平面図テンプレートの書き込みAPIで使用する入力値と期待結果
 */
public sealed record FloorPlanTemplateWriteApiCase(
    string Id,
    int TargetId,
    string Name,
    int WallNumber,
    int EntrancePositionNumber,
    int ExpectedStatus,
    int DisabledRow,
    int DisabledCol
);

/**
 * 平面図テンプレート削除APIで使用するケース
 */
public sealed record FloorPlanTemplateDeleteApiCase(
    string Id,
    int TargetId,
    int ExpectedStatus
);
