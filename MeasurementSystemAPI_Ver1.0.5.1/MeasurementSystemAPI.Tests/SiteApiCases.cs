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

    /**
     * 現場編集の値と応答ケースを保持する
     */
    public static readonly SiteEditApiCase[] EditSite =
    [
        new("edit-active-site", 1, "S002", "更新現場", true, 200),
        new("edit-code-max-32", 1, new string('S', 32), "境界現場", false, 200),
        new("edit-code-over-32", 1, new string('S', 33), "超過現場", false, 500),
        new("edit-missing-site", 999, "S999", "未登録", false, 404),
        new("edit-deleted-site", 2, "S002", "削除済み", false, 404)
    ];

    /**
     * 現場削除の対象値と応答ケースを保持する
     */
    public static readonly SiteDeleteApiCase[] DeleteSite =
    [
        new("delete-active-site", 1, false, 200),
        new("delete-missing-site", 999, false, 404),
        new("delete-already-deleted-site", 2, true, 404)
    ];

    /**
     * 現場一覧のロール別取得結果を保持する
     */
    public static readonly SiteListApiCase[] GetSites =
    [
        new("admin-sees-all-active-sites", true, 200, ["S001", "S003"]),
        new("worker-without-assignment-sees-not-found", false, 404, [])
    ];
}

/**
 * 現場編集APIで使用するケース
 */
public sealed record SiteEditApiCase(
    string Id,
    int SiteId,
    string Code,
    string Name,
    bool Complete,
    int ExpectedStatus
);

/**
 * 現場削除APIで使用するケース
 */
public sealed record SiteDeleteApiCase(
    string Id,
    int SiteId,
    bool SeedDeleted,
    int ExpectedStatus
);

/**
 * 現場一覧APIの認証ロール別ケース
 */
public sealed record SiteListApiCase(
    string Id,
    bool IsAdmin,
    int ExpectedStatus,
    string[] ExpectedSiteCodes
);
