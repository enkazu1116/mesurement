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
}
