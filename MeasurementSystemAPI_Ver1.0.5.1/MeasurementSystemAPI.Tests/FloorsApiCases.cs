namespace MeasurementSystemAPI.Tests;

/**
 * 階一覧取得APIで期待する階番号を保持する
 */
public static class FloorsApiCases
{
    /**
     * 初期階層マスタに登録されている有効な階番号
     */
    public static readonly int[] GetFloorsExpectedNumbers = [0, 1];

    public static readonly FloorSeed[] ListFloorSeeds =
    [
        new(2, 0, false),
        new(3, 2, true)
    ];

    /**
     * 階の作成・編集で使用する値と期待する結果
     */
    public static readonly FloorWriteApiCase[] AddFloor =
    [
        new("ordinary-floor", 2, 200),
        new("boundary-negative-floor-number", -1, 200)
    ];

    public static readonly FloorWriteApiCase[] EditFloor =
    [
        new("edit-active-floor", 10, 500, 1),
        new("edit-missing-floor", 10, 404, 999),
        new("edit-deleted-floor", 10, 404, 2)
    ];

    public static readonly FloorDeleteApiCase[] DeleteFloor =
    [
        new("delete-active-floor", 1, false, 200),
        new("delete-missing-floor", 999, false, 404),
        new("delete-already-deleted-floor", 2, true, 200)
    ];

    public static readonly FloorCopyApiCase[] CopyFloor =
    [
        new("copy-floor-append", 1, 2, 2, true, true, 500, 101),
        new("copy-floor-insert-before", 1, 2, 2, true, true, 500, 101),
        new("copy-missing-source", 999, 2, 2, true, true, 404, null)
    ];
}

/**
 * 階一覧テストで使用する階データ
 */
public sealed record FloorSeed(int Id, int FloorNumber, bool Deleted);

/**
 * 階の作成・編集APIで使用するケース
 */
public sealed record FloorWriteApiCase(
    string Id,
    int FloorNumber,
    int ExpectedStatus,
    int TargetId = 0
);

/**
 * 階削除APIで使用するケース
 */
public sealed record FloorDeleteApiCase(
    string Id,
    int TargetId,
    bool SeedDeleted,
    int ExpectedStatus
);

/**
 * 階複製APIで使用する要求値と複製後の期待値
 */
public sealed record FloorCopyApiCase(
    string Id,
    int SourceFloorId,
    int NewFloorNumber,
    int AnchorFloorNumber,
    bool CopyRooms,
    bool RenumberRooms,
    int ExpectedStatus,
    int? ExpectedCopiedRoomNumber
);
