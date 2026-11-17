namespace MeasurementSystemAPI.Tests;

/**
 * 現場平面図取得APIで返す平面図の期待値を保持する
 */
public sealed record FloorPlanApiCase(string ExpectedName, int ExpectedWindowCount);

public static class FloorPlanApiCases
{
    /**
     * 窓データがまだ存在しない平面図の取得ケース
     */
    public static readonly FloorPlanApiCase GetFloorPlan = new("テスト平面図", 0);

    /**
     * 平面図編集で置き換える属性と無効セルのケースを保持する
     */
    public static readonly FloorPlanEditApiCase[] EditFloorPlan =
    [
        new("replace-disabled-cells", 1, 5, 2, "更新平面図", [new(3, 4)], 200),
        new("clear-disabled-cells", 1, 2, 1, "セル解除", [], 200),
        new("edit-missing-floor-plan", 999, 4, 1, "未登録", [], 404)
    ];
}

/**
 * 平面図編集APIで使用するケース
 */
public sealed record FloorPlanEditApiCase(
    string Id,
    int FloorPlanId,
    int WallNumber,
    int EntrancePositionNumber,
    string Name,
    DisabledCellSeed[] DisabledCells,
    int ExpectedStatus
);

/**
 * 無効セル追加APIで使用する行・列番号
 */
public sealed record DisabledCellSeed(int RowNumber, int ColNumber);
