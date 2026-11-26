namespace MeasurementApp.Server.Tests;

/**
 * WindowNumberTemplateService の HTTP 成否と期待する結果を保持する
 */
public sealed record WindowNumberTemplateServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class WindowNumberTemplateServiceCases
{
    /**
     * 窓番テンプレート取得の入力ケース
     */
    public static readonly WindowNumberTemplateServiceCase[] GetCases =
    [
        new("success", 200, ServiceFixtures.WindowNumberJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 窓番テンプレート追加の入力ケース
     */
    public static readonly WindowNumberTemplateServiceCase[] AddCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 窓番テンプレート編集の入力ケース
     */
    public static readonly WindowNumberTemplateServiceCase[] EditCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];
}
