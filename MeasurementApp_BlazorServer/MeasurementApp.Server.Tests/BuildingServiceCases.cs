namespace MeasurementApp.Server.Tests;

/**
 * BuildingService の HTTP 成否と期待する結果を保持する
 */
public sealed record BuildingServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class BuildingServiceCases
{
    /**
     * 棟一覧取得の入力ケース
     */
    public static readonly BuildingServiceCase[] GetBuildingsCases =
    [
        new("success", 200, ServiceFixtures.BuildingListJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 棟追加の入力ケース
     */
    public static readonly BuildingServiceCase[] AddBuildingCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 棟編集の入力ケース
     */
    public static readonly BuildingServiceCase[] EditBuildingCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 棟複写の入力ケース（失敗時もレスポンスを返す）
     */
    public static readonly BuildingServiceCase[] CopyBuildingCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error-still-returns", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 棟削除の入力ケース
     */
    public static readonly BuildingServiceCase[] DeleteBuildingCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];
}
