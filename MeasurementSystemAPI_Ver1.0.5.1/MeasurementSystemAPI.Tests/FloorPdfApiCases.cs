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
}
