namespace MeasurementApp.Service;

/**
 * Cloud RunメタデータサーバからID Tokenを取得
 * Blazor -> APIを呼ぶときのサービス間認証
 * 
 * Cloud Runメタデータサーバは、実行環境の情報や認証トークンを取得できるHTTPエンドポイント　
 */
public sealed class GoogleIdTokenProvider
{
    // Cloud RunメタデータサーバからID Tokenを取得するためのエンドポイント
    private const string MetadataIdentityEndpoint =
        "http://metadata.google.internal/computeMetadata/v1/instance/service-accounts/default/identity";

    private static readonly HttpClient MetadataHttp = new()
    {
        // タイムアウトを3秒に設定
        Timeout = TimeSpan.FromSeconds(3),
    };

    private readonly string? _audience;
    private string? _cachedToken;
    private DateTimeOffset _cachedUntil = DateTimeOffset.MinValue;
    private readonly object _gate = new();

    public GoogleIdTokenProvider(IConfiguration configuration)
    {
        // 基底URLを設定し、APIのオリジンを取得
        // オリジン: プロトコル://ホスト:ポート
        // Webのアドレス住所
        var baseUrl = configuration["Api:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            // JWTの中にある認可情報
            // これにより、認可機能が有効化される。
            // 認可情報が不正の場合はUnatuthorized/Forbiddenになる
            _audience = $"{uri.Scheme}://{uri.Authority}";
        }

        // サービス間認証用のAudienceを設定
        _audience = configuration["Api:InvokerAudience"] ?? _audience;
    }
 
    /**
     * 認証ID Tokenを取得
     */
    public string? GetIdToken()
    {
        if (string.IsNullOrWhiteSpace(_audience))
        {
            return null;
        }

        // 排他制御で、キャッシュ更新を安全に管理する
        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(_cachedToken) && DateTimeOffset.UtcNow < _cachedUntil)
            {
                // キャッシュされたTokenがあり、有効期限内の場合はそれを返す
                return _cachedToken;
            }

            try
            {
                var url = BuildMetadataIdentityTokenUrl(_audience);

                // URLからHTTPリクエストメッセージを生成
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.TryAddWithoutValidation("Metadata-Flavor", "Google");
                
                // HTTPリクエストメッセージを送信
                using var response = MetadataHttp.Send(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                // HTTPレスポンスからID Tokenを取得
                var token = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (string.IsNullOrWhiteSpace(token))
                {
                    return null;
                }

                // トークンをキャッシュに保存
                // 有効期限を50分に設定
                _cachedToken = token.Trim();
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

    /**
     * メタデータエンドポイントURLを生成
     */
    private static string BuildMetadataIdentityTokenUrl(string audience) =>
        $"{MetadataIdentityEndpoint}?audience={Uri.EscapeDataString(audience)}";
}
