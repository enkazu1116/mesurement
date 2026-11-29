using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap.Jwt;

/**
 * IAP JWT 検証用の公開鍵ソース。
 * 本番は Google JWK、テストは固定鍵を返す。
 */
public interface IIapSigningKeySource
{
    IReadOnlyList<SecurityKey> GetValidationKeys();
}
