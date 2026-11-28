namespace MeasurementSystemAPI.Tests;

/**
 * ユーザーに割り当てる現場IDと期待する有効な割当を保持する
 */
public sealed record UserSitesPutApiCase(
    string Id,
    int[] SiteIds,
    int[] ExpectedAssignedSiteIds
);

public static class UserSitesApiCases
{
    /**
     * 既存割当の置換と空配列による全解除を検証するケース
     */
    public static readonly UserSitesPutApiCase[] PutAssigned =
    [
        new("replace-active-and-reactivate", [1, 2], [1, 2]),
        new("remove-all-assignments", [], [])
    ];

    /**
     * 割当一覧取得で有効なものだけ返すケース
     */
    public static readonly int[] GetAssignedExpectedSiteIds = [1, 3];
}
