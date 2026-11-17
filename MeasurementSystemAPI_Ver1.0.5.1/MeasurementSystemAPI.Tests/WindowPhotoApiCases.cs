namespace MeasurementSystemAPI.Tests;

/**
 * 写真APIの入力値と期待結果を保持する
 */
public static class WindowPhotoApiCases
{
    /**
     * 写真データが空の場合に登録を拒否するケース
     */
    public static readonly WindowPhotoAddApiCase[] AddWindowPhoto =
    [
        new("empty-image", 1, "", 400, "写真データが空です。"),
        new("malformed-base64", 1, "not-base64", 400, null),
        new("base64-non-image", 1, "dGVzdA==", 400, null),
        new("valid-image", 1,
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==",
            200, null)
    ];

    /**
     * 写真論理削除APIで使用する入力一覧と期待する応答を保持する
     */
    public static readonly WindowPhotoDeleteApiCase[] DeleteWindowPhotos =
    [
        new("empty-list", [], 400),
        new("delete-active-photo", [1], 200),
        new("unknown-photo-id-is-ignored", [999], 200),
        new("already-deleted-photo-is-ignored", [2], 200),
        new("delete-multiple-photos", [1, 2], 200)
    ];
}

/**
 * 写真追加APIで使用する画像入力と期待する応答
 */
public sealed record WindowPhotoAddApiCase(
    string Id,
    int WindowNumberId,
    string Image,
    int ExpectedStatus,
    string? ExpectedMessage
);

/**
 * 写真削除APIで使用する写真ID一覧
 */
public sealed record WindowPhotoDeleteApiCase(
    string Id,
    int[] PhotoIds,
    int ExpectedStatus
);
