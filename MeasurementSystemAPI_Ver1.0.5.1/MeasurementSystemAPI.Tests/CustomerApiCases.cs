namespace MeasurementSystemAPI.Tests;

/// <summary>
///     共有するテストケース
///     顧客マスタのCRUD処理向け
/// </summary>
public sealed record CustomerApiCase(
    string Id,
    string? CustomerCode,
    string? CustomerName,
    int ExpectedStatus,
    string? ExpectedMessage = null
);

/**
 * 顧客情報編集の入力値と期待結果を保持する
 */
public sealed record CustomerEditApiCase(
    string Id,
    int TargetId,
    string? CustomerCode,
    string? CustomerName,
    bool SeedDeleted,
    int ExpectedStatus,
    string? ExpectedMessage = null
);

/**
 * 顧客情報削除の入力値と期待結果を保持する
 */
public sealed record CustomerDeleteApiCase(
    string Id,
    int TargetId,
    bool SeedDeleted,
    int ExpectedStatus,
    string? ExpectedMessage = null
);

/**
 * 統合テスト用DBに登録する顧客情報を保持する
 */
public sealed record CustomerSeed(int Id, string? Code, string Name, bool Deleted = false);

public static class CustomerApiCases
{
    /**
     * 顧客追加の正常系、異常系、境界値テストケース
     */
    public static readonly CustomerApiCase[] AddCustomer =
    [
        new("valid-minimal", "C001", "顧客", 200),
        new("missing-name-null", "C002", null, 400, "顧客名が指定されていません。"),
        new("missing-name-empty", "C003", "", 400, "顧客名が指定されていません。"),
        new("missing-name-whitespace", "C006", "   ", 400, "顧客名が指定されていません。"),
        new("boundary-name-max-100", "C004", new string('あ', 100), 200),
        new("boundary-name-over-100", "C005", new string('あ', 101), 400),
        new("boundary-code-max-32", new string('C', 32), "コード境界", 200),
        new("boundary-code-over-32", new string('C', 33), "コード超過", 400)
    ];

    /**
     * 顧客情報を編集するテストケース
     */
    public static readonly CustomerEditApiCase[] EditCustomer =
    [
        new("edit-existing", 1, "EDIT01", "更新後の顧客", false, 200),
        new("edit-name-empty", 1, "EDIT02", "", false, 200),
        new("edit-name-whitespace", 1, "EDIT07", "   ", false, 200),
        new("edit-name-max-100", 1, "EDIT03", new string('あ', 100), false, 200),
        new("edit-name-over-100", 1, "EDIT04", new string('あ', 101), false, 400),
        new("edit-code-max-32", 1, new string('E', 32), "コード境界", false, 200),
        new("edit-code-over-32", 1, new string('E', 33), "コード超過", false, 400),
        new("edit-missing-id", 999, "EDIT05", "対象なし", false, 404),
        new("edit-deleted-id", 1, "EDIT06", "削除済み", true, 404)
    ];

    /**
     * 顧客情報を削除するテストケース
     */
    public static readonly CustomerDeleteApiCase[] DeleteCustomer =
    [
        new("delete-existing", 1, false, 200),
        new("delete-missing-id", 999, false, 404, "該当するデータがありません。"),
        new("delete-zero-id", 0, false, 404, "該当するデータがありません。"),
        new("delete-negative-id", -1, false, 404, "該当するデータがありません。"),
        new("delete-already-deleted", 1, true, 404, "該当するデータがありません。")
    ];

    /**
     * 一覧取得の初期データ
     */
    public static readonly CustomerSeed[] ListCustomers =
    [
        new(1, "C002", "顧客2"),
        new(2, "C001", "顧客1"),
        new(3, null, "コードなし"),
        new(4, "C003", "削除済み", true)
    ];
}
