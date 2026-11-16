using MeasurementSystemAPI.Models;

namespace MeasurementSystemAPI.Tests;

/**
 * 写真APIの入力値と期待結果を保持する
 */
public static class WindowPhotoApiCases
{
    /**
     * 写真データが空の場合に登録を拒否するケース
     */
    public static readonly WindowPhotoViewModel[] AddWindowPhoto =
    [
        new() { WindowNumberId = 1, Image = "" }
    ];
}
