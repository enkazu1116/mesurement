namespace MeasurementSystemAPI.Tests;

/**
 * 認証APIに入力するユーザー名・パスワードと期待する結果を保持する
 */
public sealed record AuthApiCase(
    string Id,
    string? UserName,
    string? Password,
    int ExpectedStatus,
    string? ExpectedMessage
);

public static class AuthApiCases
{
    /**
     * ログイン失敗・必須値不足の入力ケース
     */
    public static readonly AuthApiCase[] InvalidCredentials =
    [
        new("wrong-password", "authuser", "wrong-password", 400, "Username or password is incorrect"),
        new("unknown-user", "unknown-user", "pass1234", 400, "Username or password is incorrect"),
        new("missing-username", null, "pass1234", 400, null),
        new("empty-username", "", "pass1234", 400, null),
        new("missing-password", "authuser", null, 400, null),
        new("empty-password", "authuser", "", 400, null)
    ];
}
