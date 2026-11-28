namespace MeasurementApp.Server.Tests;

/**
 * TokenStore に入力するトークンと期待する保持状態を保持する
 */
public sealed record TokenStoreCase(
    string Id,
    string Token,
    bool ExpectTokenPresent
);

public static class TokenStoreCases
{
    /**
     * トークン設定・クリアの入力ケース
     */
    public static readonly TokenStoreCase[] SetAndClear =
    [
        new("set-plain-token", "plain-access-token", true),
        new("set-empty-then-treated-as-set", "another-token", true)
    ];
}
