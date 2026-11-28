namespace MeasurementSystemAPI.Tests;

/**
 * 部屋追加APIの要求値と期待する結果を保持する
 */
public sealed record RoomApiCase(
    string Id,
    int RoomNumber,
    int FloorPlanTemplateId,
    int ExpectedStatus
);

public static class RoomApiCases
{
    /**
     * テンプレート未指定で部屋と既定平面図を作成するケース
     */
    public static readonly RoomApiCase[] AddRoom =
    [
        new("add-room-with-default-plan", 2, 0, 200)
    ];

    /**
     * 部屋挿入ケースと既存部屋に対する採番後の期待値
     */
    public static readonly RoomInsertApiCase[] InsertRoomBefore =
    [
        new("insert-before-first-room", 1, 0, 200, 2)
    ];

    /**
     * 部屋複製ケースと複製後の番号
     */
    public static readonly RoomCopyApiCase[] CopyRoom =
    [
        new("copy-room-append", 2, 0, 200, 1, 1),
        new("copy-room-insert-before", 3, 1, 200, 1, 2),
        new("copy-room-missing-source", 2, 0, 400, 999, 0)
    ];

    /**
     * 部屋編集ケースと期待するHTTP応答
     */
    public static readonly RoomWriteApiCase[] EditRoom =
    [
        new("edit-existing-room", 10, 500, 1),
        new("edit-missing-room", 10, 404, 999),
        new("edit-deleted-room", 10, 404, 2)
    ];

    /**
     * 部屋削除ケースと初期状態
     */
    public static readonly RoomDeleteApiCase[] DeleteRoom =
    [
        new("delete-active-room", 1, false, 200),
        new("delete-missing-room", 999, false, 404),
        new("delete-already-deleted-room", 2, true, 200)
    ];
}

/**
 * 部屋挿入テストの要求値と既存部屋番号
 */
public sealed record RoomInsertApiCase(
    string Id,
    int InsertRoomNumber,
    int FloorPlanTemplateId,
    int ExpectedStatus,
    int ExpectedExistingRoomNumber
);

/**
 * 部屋複製テストの要求値と期待する結果
 */
public sealed record RoomCopyApiCase(
    string Id,
    int NewRoomNumber,
    int AnchorRoomNumber,
    int ExpectedStatus,
    int SourceRoomId,
    int ExpectedSourceRoomNumber
);

/**
 * 部屋編集APIの要求値と期待するHTTP応答
 */
public sealed record RoomWriteApiCase(
    string Id,
    int RoomNumber,
    int ExpectedStatus,
    int TargetId
);

/**
 * 部屋削除APIの初期状態と期待結果
 */
public sealed record RoomDeleteApiCase(
    string Id,
    int TargetId,
    bool SeedDeleted,
    int ExpectedStatus
);
