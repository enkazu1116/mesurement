namespace MeasurementApp.Server.Tests;

/**
 * WindowNumberService の HTTP 成否と期待する結果を保持する
 */
public sealed record WindowNumberServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class WindowNumberServiceCases
{
    /**
     * 窓番取得の入力ケース
     */
    public static readonly WindowNumberServiceCase[] GetWindowNumberCases =
    [
        new("success", 200, ServiceFixtures.WindowNumberJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 窓番追加の入力ケース
     */
    public static readonly WindowNumberServiceCase[] AddWindowNumberCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 窓番編集の入力ケース
     */
    public static readonly WindowNumberServiceCase[] EditWindowNumberCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];
}
