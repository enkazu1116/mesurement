namespace MeasurementApp.Server.Tests;

/**
 * FloorService の HTTP 成否と期待する結果を保持する
 */
public sealed record FloorServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class FloorServiceCases
{
    /**
     * 階一覧取得の入力ケース
     */
    public static readonly FloorServiceCase[] GetFloorsCases =
    [
        new("success", 200, ServiceFixtures.FloorListJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 階追加の入力ケース
     */
    public static readonly FloorServiceCase[] AddFloorCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 階編集の入力ケース
     */
    public static readonly FloorServiceCase[] EditFloorCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 階複写の入力ケース（bool 戻り値）
     */
    public static readonly FloorServiceCase[] CopyFloorCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 階削除の入力ケース
     */
    public static readonly FloorServiceCase[] DeleteFloorCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];
}
