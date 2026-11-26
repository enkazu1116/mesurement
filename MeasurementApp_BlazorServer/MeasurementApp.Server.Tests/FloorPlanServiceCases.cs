namespace MeasurementApp.Server.Tests;

/**
 * FloorPlanService の HTTP 成否と期待する結果を保持する
 */
public sealed record FloorPlanServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class FloorPlanServiceCases
{
    /**
     * 間取り取得の入力ケース
     */
    public static readonly FloorPlanServiceCase[] GetFloorPlansCases =
    [
        new("success", 200, ServiceFixtures.FloorPlanJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 間取り編集の入力ケース
     */
    public static readonly FloorPlanServiceCase[] EditFloorPlanCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];
}
