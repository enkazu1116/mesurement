namespace MeasurementApp.Server.Tests;

/**
 * LoginService（IAP セッション確認）の入力と期待結果
 */
public sealed record LoginServiceCase(
    string Id,
    bool HasIapAssertion,
    bool ExpectedSuccess
);

public static class LoginServiceCases
{
    /**
     * IAP アサーション有無のケース
     */
    public static readonly LoginServiceCase[] SessionCases =
    [
        new("with-iap", true, true),
        new("without-iap", false, false)
    ];
}
