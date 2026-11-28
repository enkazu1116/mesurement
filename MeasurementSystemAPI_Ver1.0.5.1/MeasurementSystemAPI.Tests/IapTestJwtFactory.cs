using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP JWT（ES256）をテスト用に発行する
 */
internal static class IapTestJwtFactory
{
    public const string Audience = "/projects/123456789/locations/asia-northeast1/services/measurement-api";
    public const string Issuer = "https://cloud.google.com/iap";

    public static (ECDsa ecdsa, ECDsaSecurityKey publicKey, string kid) CreateEs256Key()
    {
        var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var kid = "test-kid-1";
        var publicKey = new ECDsaSecurityKey(ECDsa.Create(ecdsa.ExportParameters(includePrivateParameters: false)))
        {
            KeyId = kid,
        };
        return (ecdsa, publicKey, kid);
    }

    public static string CreateToken(
        ECDsa privateKey,
        string kid,
        object gcip,
        string? audience = null,
        string? issuer = null,
        DateTime? expires = null,
        DateTime? notBefore = null,
        string? topLevelEmail = null,
        string? topLevelSub = null)
    {
        var now = DateTime.UtcNow;
        var signingKey = new ECDsaSecurityKey(privateKey) { KeyId = kid };
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.EcdsaSha256);

        // gcip クレームは JSON 文字列として載せる
        var gcipJson = JsonSerializer.Serialize(gcip);
        var claims = new List<Claim>
        {
            new("gcip", gcipJson, JsonClaimValueTypes.Json),
        };

        if (!string.IsNullOrWhiteSpace(topLevelEmail))
        {
            claims.Add(new Claim("email", topLevelEmail));
        }

        if (!string.IsNullOrWhiteSpace(topLevelSub))
        {
            claims.Add(new Claim("sub", topLevelSub));
        }

        var token = new JwtSecurityToken(
            issuer: issuer ?? Issuer,
            audience: audience ?? Audience,
            claims: claims,
            notBefore: notBefore ?? now.AddMinutes(-1),
            expires: expires ?? now.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
