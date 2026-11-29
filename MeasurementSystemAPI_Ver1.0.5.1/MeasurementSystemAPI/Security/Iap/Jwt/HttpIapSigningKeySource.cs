using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap.Jwt;

/**
 * Google IAP公開JWKを取得してキャッシュする
 * Googleで固定の公開URLでトークンの署名が正しいか検証するためのURL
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

    /**
     * 検証された公開鍵を取得する
     */
    public IReadOnlyList<SecurityKey> GetValidationKeys()
    {
        lock (_gate)
        {
            if (_cachedKeys is not null && DateTimeOffset.UtcNow - _cachedAt < _cacheDuration)
            {
                // キャッシュされている場合は、キャッシュされたキーを返す
                return _cachedKeys;
            }

            _cachedKeys = FetchKeys();
            _cachedAt = DateTimeOffset.UtcNow;
            return _cachedKeys;
        }
    }

    /**
     * 公開URLからJWKを取得して、シグニングキーを取得する
     * シグニングキー: トークンの署名が正しいか検証するためのキー
     */
    private IReadOnlyList<SecurityKey> FetchKeys()
    {
        // 公開URLからJWKを取得する
        using var response = _http.GetAsync(_jwksUrl).GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        
        // レスポンスをJSON形式で取得
        // JSONからJWKセットを作成
        // JWKセットからシグニングキーを取得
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
