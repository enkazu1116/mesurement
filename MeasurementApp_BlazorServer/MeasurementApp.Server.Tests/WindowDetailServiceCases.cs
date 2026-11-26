namespace MeasurementApp.Server.Tests;

/**
 * WindowDetailService の HTTP 成否と期待する結果を保持する
 */
public sealed record WindowDetailServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class WindowDetailServiceCases
{
    /**
     * 窓詳細取得の入力ケース
     */
    public static readonly WindowDetailServiceCase[] GetWindowDetailCases =
    [
        new("success", 200, ServiceFixtures.WindowDetailJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 窓詳細編集の入力ケース
     */
    public static readonly WindowDetailServiceCase[] EditWindowDetailCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];
}
