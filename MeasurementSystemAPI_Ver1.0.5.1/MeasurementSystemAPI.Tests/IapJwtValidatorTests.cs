using MeasurementSystemAPI.Security.Iap;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MeasurementSystemAPI.Tests;

public sealed class IapJwtValidatorTests : IDisposable
{
    private readonly ECDsa _privateKey;
    private readonly ECDsaSecurityKey _publicKey;
    private readonly string _kid;
    private readonly IapJwtValidator _validator;

    public IapJwtValidatorTests()
    {
        (_privateKey, _publicKey, _kid) = IapTestJwtFactory.CreateEs256Key();
        _validator = new IapJwtValidator(
            new IapJwtOptions { Audience = IapTestJwtFactory.Audience },
            new[] { _publicKey });
    }

    public static IEnumerable<object[]> ProviderKindCases =>
        IapJwtValidatorCases.ProviderKinds.Select(testCase => new object[] { testCase });

    /**
     * JWTが無い場合は検証に失敗する
     */
    [Fact]
    public void Validate_missing_token_returns_failure()
    {
        // IAP JWT 無しで検証
        var result = _validator.Validate(null);

        // 異常系テストを検証
        Assert.False(result.Succeeded);
        Assert.Equal("missing_iap_jwt", result.Error);
    }

    /**
     * aud が一致しない JWT は検証に失敗する
     */
    [Fact]
    public void Validate_wrong_audience_returns_failure()
    {
        var jwt = IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            gcip: PasswordGcip("user@example.com", "sub-1"),
            audience: "/projects/0/locations/asia-northeast1/services/other");

        // IAP JWT を検証
        var result = _validator.Validate(jwt);

        // 異常系テストを検証
        Assert.False(result.Succeeded);
        Assert.StartsWith("token_invalid:", result.Error);
    }

    /**
     * Email/Password プロバイダの gcip からユーザー情報を取得できる
     */
    [Fact]
    public void Validate_password_provider_returns_identity()
    {
        var jwt = IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            gcip: PasswordGcip("external@example.com", "gcip-sub-password"));

        // IAP JWT を検証
        var result = _validator.Validate(jwt);

        // レスポンスを取得し、認証結果を検証
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Identity);
        Assert.Equal("external@example.com", result.Identity!.Email);
        Assert.Equal("gcip-sub-password", result.Identity.Subject);
        Assert.Equal("password", result.Identity.SignInProvider);
        Assert.Equal(IapSignInProviderKind.Password, result.Identity.ProviderKind);
    }

    /**
     * 外部 IdP（SAML）の gcip からユーザー情報を取得できる
     */
    [Fact]
    public void Validate_saml_provider_returns_identity()
    {
        var jwt = IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            gcip: new
            {
                auth_time = 1_553_219_869,
                email = "partner@external-idp.example",
                email_verified = true,
                name = "Partner User",
                sub = "gcip-sub-saml",
                firebase = new
                {
                    sign_in_provider = "saml.partnerIdp",
                    sign_in_attributes = new
                    {
                        role = "admin",
                        group = "partners",
                    },
                    identities = new Dictionary<string, string[]>
                    {
                        ["email"] = new[] { "partner@external-idp.example" },
                        ["saml.partnerIdp"] = new[] { "partner@external-idp.example" },
                    },
                },
            });

        // IAP JWT を検証
        var result = _validator.Validate(jwt);

        // レスポンスを取得し、認証結果を検証
        Assert.True(result.Succeeded);
        Assert.Equal(IapSignInProviderKind.Saml, result.Identity!.ProviderKind);
        Assert.Equal("saml.partnerIdp", result.Identity.SignInProvider);
        Assert.Equal("admin", result.Identity.SignInAttributes["role"]);
    }

    /**
     * 外部 IdP（OIDC）の gcip からユーザー情報を取得できる
     */
    [Fact]
    public void Validate_oidc_provider_returns_identity()
    {
        var jwt = IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            gcip: new
            {
                email = "oidc-user@example.com",
                email_verified = true,
                sub = "gcip-sub-oidc",
                firebase = new
                {
                    sign_in_provider = "oidc.partner",
                },
            });

        // IAP JWT を検証
        var result = _validator.Validate(jwt);

        // レスポンスを取得し、認証結果を検証
        Assert.True(result.Succeeded);
        Assert.Equal(IapSignInProviderKind.Oidc, result.Identity!.ProviderKind);
    }

    /**
     * securetoken プレフィックス付き email を除去できる
     */
    [Fact]
    public void StripIssuerPrefix_removes_securetoken_prefix()
    {
        var raw = "securetoken.google.com/demo-project/tenant-a:user@example.com";

        // プレフィックス除去を実行
        var stripped = IapJwtValidator.StripIssuerPrefix(raw);

        // 除去結果を検証
        Assert.Equal("user@example.com", stripped);
    }

    /**
     * テストケースを使用し、異なる sign_in_provider を分類する
     */
    [Theory]
    [MemberData(nameof(ProviderKindCases))]
    public void ClassifyProvider_uses_shared_cases(IapProviderCase testCase)
    {
        // プロバイダ分類を実行
        var actual = IapJwtValidator.ClassifyProvider(testCase.Provider);

        // 期待する分類結果を検証
        Assert.Equal(testCase.ExpectedKind, actual);
    }

    private static object PasswordGcip(string email, string sub) => new
    {
        auth_time = 1_553_219_869,
        email,
        email_verified = true,
        name = "External User",
        sub,
        firebase = new
        {
            sign_in_provider = "password",
            identities = new Dictionary<string, string[]>
            {
                ["email"] = new[] { email },
            },
        },
    };

    public void Dispose() => _privateKey.Dispose();
}
