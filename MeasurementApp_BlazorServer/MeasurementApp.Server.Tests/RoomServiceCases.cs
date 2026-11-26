namespace MeasurementApp.Server.Tests;

/**
 * RoomService の HTTP 成否と期待する結果を保持する
 */
public sealed record RoomServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class RoomServiceCases
{
    /**
     * 部屋追加の入力ケース
     */
    public static readonly RoomServiceCase[] AddRoomCases =
    [
        new("success", 200, ServiceFixtures.RoomJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 部屋挿入・複写・削除の入力ケース（失敗時もレスポンスを返す）
     */
    public static readonly RoomServiceCase[] MutationWithoutStatusCheckCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error-still-returns", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 部屋編集の入力ケース
     */
    public static readonly RoomServiceCase[] EditRoomCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];
}
