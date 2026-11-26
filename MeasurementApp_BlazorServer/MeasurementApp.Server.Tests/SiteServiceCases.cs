namespace MeasurementApp.Server.Tests;

/**
 * SiteService の HTTP 成否と期待する結果を保持する
 */
public sealed record SiteServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class SiteServiceCases
{
    /**
     * 現場一覧取得の入力ケース
     */
    public static readonly SiteServiceCase[] GetSitesCases =
    [
        new("success", 200, ServiceFixtures.SiteListJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 現場追加の入力ケース（失敗時もレスポンスを返す）
     */
    public static readonly SiteServiceCase[] AddSiteCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error-still-returns", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 現場編集の入力ケース
     */
    public static readonly SiteServiceCase[] EditSiteCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 現場削除の入力ケース
     */
    public static readonly SiteServiceCase[] DeleteSiteCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];
}
