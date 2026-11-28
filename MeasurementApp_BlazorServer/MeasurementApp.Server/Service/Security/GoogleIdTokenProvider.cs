namespace MeasurementApp.Service;

/**
 * Cloud Run メタデータサーバから ID トークンを取得する。
 * API の roles/run.invoker 検証用（IAP JWT とは別）。
 * ローカルでは null を返し、呼び出し側でスキップする。
 */
public sealed class GoogleIdTokenProvider
{
    private static readonly HttpClient MetadataHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(3),
    };

    private readonly string? _audience;
    private string? _cachedToken;
    private DateTimeOffset _cachedUntil = DateTimeOffset.MinValue;
    private readonly object _gate = new();

    public GoogleIdTokenProvider(IConfiguration configuration)
    {
        // 既定は Api:BaseUrl のオリジン（Cloud Run サービス URL）
        var baseUrl = configuration["Api:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            _audience = $"{uri.Scheme}://{uri.Authority}";
        }

        _audience = configuration["Api:InvokerAudience"] ?? _audience;
    }

    public string? GetIdToken()
    {
        if (string.IsNullOrWhiteSpace(_audience))
        {
            return null;
        }

        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(_cachedToken) && DateTimeOffset.UtcNow < _cachedUntil)
            {
                return _cachedToken;
            }

            try
            {
                var url =
                    $"http://metadata.google.internal/computeMetadata/v1/instance/service-accounts/default/identity?audience={Uri.EscapeDataString(_audience)}";
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.TryAddWithoutValidation("Metadata-Flavor", "Google");
                using var response = MetadataHttp.Send(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var token = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (string.IsNullOrWhiteSpace(token))
                {
                    return null;
                }

                _cachedToken = token.Trim();
                // メタデータトークンは通常 1h。余裕を見て 50 分キャッシュ
                _cachedUntil = DateTimeOffset.UtcNow.AddMinutes(50);
                return _cachedToken;
            }
            catch
            {
                // ローカル開発などメタデータが無い環境
                return null;
            }
        }
    }
}
