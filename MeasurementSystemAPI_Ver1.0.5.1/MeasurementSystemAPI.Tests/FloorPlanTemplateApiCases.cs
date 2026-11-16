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
}
