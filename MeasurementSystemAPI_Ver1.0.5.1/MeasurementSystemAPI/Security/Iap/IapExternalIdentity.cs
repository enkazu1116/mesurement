namespace MeasurementSystemAPI.Security.Iap;

/// <summary>
/// IAP JWT（external identities / gcip）から取り出したエンドユーザー識別子。
/// </summary>
public sealed class IapExternalIdentity
{
    public required string Subject { get; init; }

    public string? Email { get; init; }

    public bool EmailVerified { get; init; }

    public string? DisplayName { get; init; }

    /// <summary>firebase.sign_in_provider の生値（password / google.com / saml.* / oidc.* 等）。</summary>
    public required string SignInProvider { get; init; }

    public IapSignInProviderKind ProviderKind { get; init; }

    /// <summary>SAML/OIDC の sign_in_attributes（あれば）。</summary>
    public IReadOnlyDictionary<string, string> SignInAttributes { get; init; }
        = new Dictionary<string, string>();
}
