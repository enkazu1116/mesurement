namespace MeasurementSystemAPI.Tests;

/**
 * アプリユーザー紐付けに入力するプロバイダと期待する結果を保持する
 */
public sealed record AppUserAuthenticatorCase(
    string Id,
    string Email,
    string Subject,
    string SignInProvider,
    bool DirectoryHasUser,
    bool ExpectedSucceeded,
    string? ExpectedError
);

public static class AppUserAuthenticatorCases
{
    /**
     * 許可プロバイダ・未登録・拒否プロバイダのケース
     */
    public static readonly AppUserAuthenticatorCase[] AuthenticateCases =
    [
        new("password-provisioned", "ext@example.com", "sub-pw", "password", true, true, null),
        new("saml-provisioned", "saml@partner.example", "sub-saml", "saml.partner", true, true, null),
        new("password-unprovisioned", "unknown@example.com", "sub-unknown", "password", false, false, "user_not_provisioned"),
        new("facebook-rejected", "fb@example.com", "sub-fb", "facebook.com", true, false, "provider_not_allowed")
    ];
}
