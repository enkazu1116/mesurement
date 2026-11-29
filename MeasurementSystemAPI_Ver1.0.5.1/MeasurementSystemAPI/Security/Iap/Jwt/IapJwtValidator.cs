using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using MeasurementSystemAPI.Security.Iap.Identity;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap.Jwt;

/// <summary>
/// IAP JWT（x-goog-iap-jwt-assertion）を検証
/// Google Cloud Identity Platform（GCIP）から外部IDを取り出す
/// 本番: IAP公開鍵を使用
/// テスト: 注入したSecurityKeyを使用
/// </summary>
public sealed class IapJwtValidator
{
    public const string AssertionHeaderName = "x-goog-iap-jwt-assertion";

    private readonly IapJwtOptions _options;
    private readonly IIapSigningKeySource? _keySource;
    private readonly IEnumerable<SecurityKey>? _validationKeys;

    public IapJwtValidator(IapJwtOptions options, IEnumerable<SecurityKey> validationKeys)
    {
        _options = options;
        _validationKeys = validationKeys;
    }

    public IapJwtValidator(IapJwtOptions options, IIapSigningKeySource keySource)
    {
        _options = options;
        _keySource = keySource;
    }

    public IapJwtValidationResult Validate(string? jwt)
    {
        if (string.IsNullOrWhiteSpace(jwt))
        {
            // トークンが空の場合は、失敗とする
            return IapJwtValidationResult.Fail("missing_iap_jwt");
        }
        if (string.IsNullOrWhiteSpace(_options.Audience))
        {
            // 期待するaudが設定されていない場合は、失敗とする
            return IapJwtValidationResult.Fail("audience_not_configured");
        }

        // シグニングキーを取得
        var signingKeys = _keySource?.GetValidationKeys() ?? _validationKeys
            ?? Array.Empty<SecurityKey>();

        // トークンを検証
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = signingKeys,
            ClockSkew = TimeSpan.FromSeconds(_options.ClockSkewSeconds),
            ValidAlgorithms = new[] { SecurityAlgorithms.EcdsaSha256 },
        };

        try
        {
            var handler = new JwtSecurityTokenHandler();

            // トークンを検証し、ClaimsPrincipalを作成
            // ClaimsPrincipalから外部IDを取り出す
            var principal = handler.ValidateToken(jwt, parameters, out _);
            var identity = ExtractIdentity(principal);
            if (identity is null)
            {
                // 外部IDが取得できない場合は、失敗とする
                return IapJwtValidationResult.Fail("gcip_missing_or_invalid");
            }

            return IapJwtValidationResult.Success(identity);
        }
        catch (SecurityTokenException ex)
        {
            // トークンの検証に失敗した場合は、失敗とする
            return IapJwtValidationResult.Fail($"token_invalid:{ex.GetType().Name}");
        }
    }

    /**
     * ClaimsPrincipalから外部IDを取り出す
     */
    internal static IapExternalIdentity? ExtractIdentity(ClaimsPrincipal principal)
    {
        // Identity Platformの場合、gcip claimを使用し、外部IDを取り出す
        var gcipRaw = principal.FindFirst("gcip")?.Value;
        if (!string.IsNullOrWhiteSpace(gcipRaw))
        {
            return ExtractFromGcip(principal, gcipRaw);
        }

        // 通常のGoogle IAP JWTを受け付ける
        return ExtractFromGoogleIap(principal);
    }

    /**
     * Google Cloud Identity Platform（GCIP）claimを使用し、外部IDを取り出す
     */
    private static IapExternalIdentity? ExtractFromGcip(ClaimsPrincipal principal, string gcipRaw)
    {
        using var doc = JsonDocument.Parse(gcipRaw);
        var root = doc.RootElement;

        // subを取得
        var subject = root.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(subject))
        {
            // top-level sub は securetoken プレフィックス付きのことがあるが、gcip.sub を優先
            subject = StripIssuerPrefix(principal.FindFirst("sub")?.Value);
        }
        if (string.IsNullOrWhiteSpace(subject))
        {
            // subが取得できない場合は、失敗とする
            return null;
        }

        // emailを取得
        var email = root.TryGetProperty("email", out var emailEl) ? emailEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(email))
        {
            // emailが取得できない場合は、StripIssuerPrefixを使用してemailを取得
            email = StripIssuerPrefix(principal.FindFirst(ClaimTypes.Email)?.Value
                ?? principal.FindFirst("email")?.Value);
        }

        var emailVerified = root.TryGetProperty("email_verified", out var verifiedEl)
            && verifiedEl.ValueKind == JsonValueKind.True;

        var displayName = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;

        var signInProvider = "unknown";

        // sign_in_providerを取得
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("firebase", out var firebase) && firebase.ValueKind == JsonValueKind.Object)
        {
            if (firebase.TryGetProperty("sign_in_provider", out var providerEl))
            {
                // sign_in_providerが取得できない場合は、unknownとする
                signInProvider = providerEl.GetString() ?? "unknown";
            }

            // ENUMからsign_in_providerを取得
            if (firebase.TryGetProperty("sign_in_attributes", out var attrs)
                && attrs.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in attrs.EnumerateObject())
                {
                    attributes[prop.Name] = prop.Value.ToString();
                }
            }
        }

        return new IapExternalIdentity
        {
            Subject = subject!,
            Email = email,
            EmailVerified = emailVerified,
            DisplayName = displayName,
            SignInProvider = signInProvider,
            ProviderKind = ClassifyProvider(signInProvider),
            SignInAttributes = attributes,
        };
    }

    private static IapExternalIdentity? ExtractFromGoogleIap(ClaimsPrincipal principal)
    {
        var email = StripIssuerPrefix(principal.FindFirst(ClaimTypes.Email)?.Value
            ?? principal.FindFirst("email")?.Value);
        var subject = StripIssuerPrefix(principal.FindFirst("sub")?.Value);
        if (string.IsNullOrWhiteSpace(subject) && string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var emailVerified = string.Equals(
            principal.FindFirst("email_verified")?.Value,
            "true",
            StringComparison.OrdinalIgnoreCase);

        return new IapExternalIdentity
        {
            Subject = subject ?? email!,
            Email = email,
            EmailVerified = emailVerified,
            DisplayName = principal.FindFirst("name")?.Value,
            SignInProvider = "google.com",
            ProviderKind = IapSignInProviderKind.Google,    // Googleから取得を固定
        };
    }

    internal static IapSignInProviderKind ClassifyProvider(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return IapSignInProviderKind.Unknown;
        }

        if (string.Equals(provider, "password", StringComparison.OrdinalIgnoreCase))
        {
            return IapSignInProviderKind.Password;
        }

        if (string.Equals(provider, "google.com", StringComparison.OrdinalIgnoreCase))
        {
            return IapSignInProviderKind.Google;
        }

        if (provider.StartsWith("saml.", StringComparison.OrdinalIgnoreCase))
        {
            return IapSignInProviderKind.Saml;
        }

        if (provider.StartsWith("oidc.", StringComparison.OrdinalIgnoreCase))
        {
            return IapSignInProviderKind.Oidc;
        }

        return IapSignInProviderKind.Other;
    }

    /// <summary>
    /// IAP external identities では email/sub が
    /// securetoken.google.com/PROJECT[/TENANT]:value 形式になることがある。
    /// </summary>
    internal static string? StripIssuerPrefix(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        const string marker = "securetoken.google.com/";
        if (!value.StartsWith(marker, StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var colon = value.LastIndexOf(':');
        return colon >= 0 && colon < value.Length - 1
            ? value[(colon + 1)..]
            : value;
    }
}
