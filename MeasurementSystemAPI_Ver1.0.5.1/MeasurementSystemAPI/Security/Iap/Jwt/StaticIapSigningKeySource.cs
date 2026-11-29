using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap.Jwt;

/**
 * テストまたは明示注入用の固定公開鍵ソース
 */
public sealed class StaticIapSigningKeySource : IIapSigningKeySource
{
    private readonly IReadOnlyList<SecurityKey> _keys;

    public StaticIapSigningKeySource(IEnumerable<SecurityKey> keys)
    {
        _keys = keys.ToList();
    }

    public IReadOnlyList<SecurityKey> GetValidationKeys() => _keys;
}
