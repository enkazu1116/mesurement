using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap;

/**
 * Google IAP 公開 JWK を取得してキャッシュする。
 * https://www.gstatic.com/iap/verify/public_key-jwk
 */
public sealed class HttpIapSigningKeySource : IIapSigningKeySource
{
    public const string DefaultJwksUrl = "https://www.gstatic.com/iap/verify/public_key-jwk";

    private readonly HttpClient _http;
    private readonly string _jwksUrl;
    private readonly TimeSpan _cacheDuration;
    private IReadOnlyList<SecurityKey>? _cachedKeys;
    private DateTimeOffset _cachedAt = DateTimeOffset.MinValue;
    private readonly object _gate = new();

    public HttpIapSigningKeySource(HttpClient http, string? jwksUrl = null, TimeSpan? cacheDuration = null)
    {
        _http = http;
        _jwksUrl = string.IsNullOrWhiteSpace(jwksUrl) ? DefaultJwksUrl : jwksUrl!;
        _cacheDuration = cacheDuration ?? TimeSpan.FromHours(6);
    }

    public IReadOnlyList<SecurityKey> GetValidationKeys()
    {
        lock (_gate)
        {
            if (_cachedKeys is not null && DateTimeOffset.UtcNow - _cachedAt < _cacheDuration)
            {
                return _cachedKeys;
            }

            _cachedKeys = FetchKeys();
            _cachedAt = DateTimeOffset.UtcNow;
            return _cachedKeys;
        }
    }

    private IReadOnlyList<SecurityKey> FetchKeys()
    {
        using var response = _http.GetAsync(_jwksUrl).GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        var json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var jwks = new JsonWebKeySet(json);
        var keys = jwks.GetSigningKeys().ToList();
        if (keys.Count == 0)
        {
            throw new InvalidOperationException("IAP JWKS returned no signing keys.");
        }

        return keys;
    }
}
