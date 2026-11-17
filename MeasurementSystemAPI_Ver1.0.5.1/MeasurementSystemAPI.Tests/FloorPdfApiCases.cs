namespace MeasurementSystemAPI.Tests;

/**
 * 階層PDF一覧取得で使用する初期データを保持する
 */
public sealed record FloorPdfSeed(
    int Id,
    int FloorId,
    string FileName,
    bool Deleted
);

public static class FloorPdfApiCases
{
    /**
     * 有効なPDFを返し、削除済みPDFを除外する一覧ケース
     */
    public static readonly FloorPdfSeed[] ListFloorPdfs =
    [
        new(1, 10, "floor-10.pdf", false),
        new(2, 10, "deleted.pdf", true)
    ];

    /**
     * PDFアップロード時のファイル名・階IDと期待する応答を保持する
     */
    public static readonly FloorPdfUploadApiCase[] UploadPdf =
    [
        new("empty-file", "drawing.pdf", 1, 0, 400),
        new("non-pdf-file", "drawing.txt", 1, 8, 400),
        new("missing-floor", "drawing.pdf", 999, 8, 404),
        new("valid-pdf", "drawing.PDF", 1, 8, 200)
    ];

    /**
     * PDF URL取得時の有効・削除済み・未登録ケースを保持する
     */
    public static readonly FloorPdfUrlApiCase[] GetPdfUrl =
    [
        new("active-pdf", 10, false, 200),
        new("deleted-pdf", 10, true, 404),
        new("missing-pdf", 999, false, 404)
    ];

    /**
     * PDF本体の登録行・ストレージオブジェクト別取得ケースを保持する
     */
    public static readonly FloorPdfFileApiCase[] GetPdf =
    [
        new("missing-pdf-record", false, false, 404),
        new("missing-storage-object", true, false, 404),
        new("existing-storage-object", true, true, 200)
    ];

    /**
     * PDF削除時の対象IDと期待する応答を保持する
     */
    public static readonly FloorPdfDeleteApiCase[] DeletePdf =
    [
        new("active-pdf", 1, false, 200),
        new("missing-pdf", 999, false, 404),
        new("already-deleted-pdf", 2, true, 200)
    ];
}

/**
 * PDFアップロードAPIで使用するケース
 */
public sealed record FloorPdfUploadApiCase(
    string Id,
    string FileName,
    int FloorId,
    int ContentLength,
    int ExpectedStatus
);

/**
 * PDF URL取得APIで使用するケース
 */
public sealed record FloorPdfUrlApiCase(
    string Id,
    int FloorId,
    bool Deleted,
    int ExpectedStatus
);

/**
 * PDF削除APIで使用するケース
 */
public sealed record FloorPdfDeleteApiCase(
    string Id,
    int TargetId,
    bool SeedDeleted,
    int ExpectedStatus
);

/**
 * PDF本体取得APIで使用するケース
 */
public sealed record FloorPdfFileApiCase(
    string Id,
    bool HasDatabaseRecord,
    bool HasStorageObject,
    int ExpectedStatus
);
