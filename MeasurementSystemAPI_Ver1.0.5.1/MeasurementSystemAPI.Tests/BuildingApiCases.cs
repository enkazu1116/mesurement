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
}
