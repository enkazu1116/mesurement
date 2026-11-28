using MeasurementSystemAPI.Security.Iap;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP JWT 検証に入力するプロバイダ名と期待する分類結果を保持する
 */
public sealed record IapProviderCase(
    string Id,
    string Provider,
    IapSignInProviderKind ExpectedKind
);

public static class IapJwtValidatorCases
{
    /**
     * sign_in_provider の分類ケース
     */
    public static readonly IapProviderCase[] ProviderKinds =
    [
        new("password", "password", IapSignInProviderKind.Password),
        new("google", "google.com", IapSignInProviderKind.Google),
        new("saml", "saml.corp", IapSignInProviderKind.Saml),
        new("oidc", "oidc.corp", IapSignInProviderKind.Oidc),
        new("other", "facebook.com", IapSignInProviderKind.Other)
    ];
}
