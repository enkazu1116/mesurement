// Security/BearerAuthHandler.cs
using System.Diagnostics;
using System.Net.Http.Headers;

public sealed class BearerAuthHandler : DelegatingHandler
{
    private readonly ITokenStore _tokens;
    public BearerAuthHandler(ITokenStore tokens) => _tokens = tokens;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = _tokens.AccessToken;

        // 期限切れに近い場合の処理（必要ならリフレッシュ処理をここで）
        // if (_tokens.ExpiresAt is { } exp && exp <= DateTimeOffset.UtcNow.AddMinutes(1)) { ... }

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, ct);

        // 401対応（ログアウト or リフレッシュ再試行など。ここでは簡単にクリアのみ）
        // if (response.StatusCode == HttpStatusCode.Unauthorized) { _tokens.Clear(); }

        Debug.WriteLine($"Bearer token exists: {!string.IsNullOrWhiteSpace(_tokens.AccessToken)}");

        return response;
    }
}
