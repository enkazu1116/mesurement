namespace MeasurementSystemAPI.Tests;

/**
 * 棟一覧取得で使用する棟データを保持する
 */
public sealed record BuildingSeed(
    int Id,
    int BuildingNumber,
    string Name,
    bool Deleted
);

/**
 * 棟の作成・編集APIで使用する入力値と期待するHTTP結果を保持する
 */
public sealed record BuildingWriteApiCase(
    string Id,
    int BuildingNumber,
    string? BuildingName,
    int ExpectedStatus,
    string? ExpectedMessage = null,
    int TargetId = 0
);

/**
 * 棟削除APIで使用する初期状態と期待結果を保持する
 */
public sealed record BuildingDeleteApiCase(
    string Id,
    int TargetId,
    bool SeedDeleted,
    int ExpectedStatus
);

/**
 * 棟挿入APIで使用する値と現在の期待動作を保持する
 */
public sealed record BuildingInsertApiCase(
    string Id,
    int BuildingId,
    int BuildingNumber,
    string BuildingName,
    int ExpectedStatus,
    string? ExpectedMessage = null
);

/**
 * 棟複製APIの入力値と期待する採番結果を保持する
 */
public sealed record BuildingCopyApiCase(
    string Id,
    int SourceBuildingId,
    int NewBuildingNumber,
    int AnchorBuildingNumber,
    string NewBuildingName
);

public static class BuildingApiCases
{
    /**
     * 棟番号で並べ替え、削除済みデータを除外する一覧ケース
     */
    public static readonly BuildingSeed[] ListBuildings =
    [
        new(1, 2, "棟2", false),
        new(2, 1, "棟1", false),
        new(3, 3, "削除済み棟", true)
    ];

    /**
     * 棟追加で使用する正常系・境界値テストケース
     */
    public static readonly BuildingWriteApiCase[] AddBuilding =
    [
        new("ordinary-name", 4, "新しい棟", 200),
        new("optional-name-null", 5, null, 200),
        new("boundary-name-max-64", 6, new string('棟', 64), 200),
        new("boundary-name-over-64", 7, new string('棟', 65), 400),
        new("boundary-negative-number", -1, "負数の棟番号", 200)
    ];

    /**
     * 棟編集で使用する正常系・異常系・境界値テストケース
     */
    public static readonly BuildingWriteApiCase[] EditBuilding =
    [
        new("edit-active", 10, "更新後の棟", 200, TargetId: 1),
        new("edit-name-max-64", 11, new string('棟', 64), 200, TargetId: 1),
        new("edit-name-over-64", 12, new string('棟', 65), 400, TargetId: 1),
        new("edit-missing-id", 10, "対象なし", 404, TargetId: 999),
        new("edit-deleted-id", 10, "削除済み対象", 404, TargetId: 3)
    ];

    /**
     * 棟挿入APIの入力境界とDB制約時の結果を検証する
     */
    public static readonly BuildingInsertApiCase[] InsertBuildingBefore =
    [
        new("empty-name", 1, 2, "", 400),
        new("insert-before-existing-number", 1, 2, "挿入棟", 400),
        new("insert-at-new-number", 2, 4, "新規番号の棟", 400)
    ];

    /**
     * 棟削除で使用する初期状態と結果のテストケース
     */
    public static readonly BuildingDeleteApiCase[] DeleteBuilding =
    [
        new("delete-active", 1, false, 200),
        new("delete-missing-id", 999, false, 404),
        new("delete-already-deleted", 3, true, 200)
    ];

    /**
     * 棟を複製して末尾または指定番号へ挿入するケース
     */
    public static readonly BuildingCopyApiCase[] CopyBuilding =
    [
        new("copy-append", 1, 4, 0, "末尾複製棟"),
        new("copy-insert-before", 1, 1, 2, "挿入複製棟")
    ];
}
