namespace MeasurementSystemAPI.Tests;

/**
 * 現場追加APIの入力値と期待する結果を保持する
 */
public sealed record SiteApiCase(
    string Id,
    string? SiteCode,
    string? SiteName,
    int ExpectedStatus,
    string? ExpectedMessage = null
);

public static class SiteApiCases
{
    /**
     * 現場追加の正常系・異常系・境界値テストケース
     */
    public static readonly SiteApiCase[] AddSite =
    [
        new("valid-site", "S001", "テスト現場", 200),
        new("missing-name-null", "S002", null, 400, "現場名が指定されていません。"),
        new("missing-name-empty", "S003", "", 400, "現場名が指定されていません。"),
        new("boundary-code-max-32", new string('S', 32), "コード境界", 200),
        new("boundary-code-over-32", new string('S', 33), "コード超過", 400)
    ];
}
