using MeasurementSystemAPI.Security.Iap.Identity;
using MeasurementSystemAPI.Security.Iap.Jwt;

namespace MeasurementSystemAPI.Security.Iap.Users;

/// <summary>
/// IAP JWT 検証 + アプリユーザー紐付け
/// Blazorはパスワードを扱わず、APIが認可の正となる
/// </summary>
public sealed class AppUserAuthenticator
{
    private readonly IapJwtValidator _jwtValidator;
    private readonly IAppUserDirectory _directory;

    public AppUserAuthenticator(IapJwtValidator jwtValidator, IAppUserDirectory directory)
    {
        _jwtValidator = jwtValidator;
        _directory = directory;
    }

    public async Task<AppUserAuthResult> AuthenticateAsync(
        string? iapJwt,
        CancellationToken cancellationToken = default)
    {
        var validation = _jwtValidator.Validate(iapJwt);
        if (!validation.Succeeded || validation.Identity is null)
        {
            return AppUserAuthResult.Fail(validation.Error ?? "iap_validation_failed");
        }

        // Email/Password と外部 IdP（SAML/OIDC）を許可。匿名等は拒否。
        if (validation.Identity.ProviderKind is not (
            IapSignInProviderKind.Password or
            IapSignInProviderKind.Google or
            IapSignInProviderKind.Saml or
            IapSignInProviderKind.Oidc))
        {
            return AppUserAuthResult.Fail("provider_not_allowed");
        }

        var link = await _directory.FindByIdentityAsync(validation.Identity, cancellationToken);
        if (link is null)
        {
            return AppUserAuthResult.Fail("user_not_provisioned");
        }

        return AppUserAuthResult.Success(validation.Identity, link);
    }
}

public sealed class AppUserAuthResult
{
    public bool Succeeded { get; private init; }

    public IapExternalIdentity? Identity { get; private init; }

    public AppUserLink? User { get; private init; }

    public string? Error { get; private init; }

    public static AppUserAuthResult Success(IapExternalIdentity identity, AppUserLink user) => new()
    {
        Succeeded = true,
        Identity = identity,
        User = user,
    };

    public static AppUserAuthResult Fail(string error) => new()
    {
        Succeeded = false,
        Error = error,
    };
}
