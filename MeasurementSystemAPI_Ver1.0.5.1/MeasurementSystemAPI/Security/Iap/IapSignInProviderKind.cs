namespace MeasurementSystemAPI.Security.Iap;

/// <summary>
/// Identity Platform の sign_in_provider 分類。
/// Email/Password と外部 IdP（SAML/OIDC）を併用する前提。
/// </summary>
public enum IapSignInProviderKind
{
    Unknown = 0,
    Password = 1,
    Google = 2,
    Saml = 3,
    Oidc = 4,
    Other = 5,
}
