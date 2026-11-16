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
}
