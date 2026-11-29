namespace MeasurementSystemAPI.Security.Iap.Identity;

/// <summary>
/// Identity Platformのsign_in_providerの分類
/// Email/Passwordと外部IdP（SAML/OIDC）を併用する前提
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
