using System.Net.Http.Headers;

namespace MeasurementApp.Service
{
    /// <summary>
    /// Blazor Server向け：TokenStoreから毎回Bearerを付与してWebAPIを呼ぶためのラッパー。
    /// DelegatingHandler + IHttpClientFactory で Scoped の TokenStore を扱うと、
    /// handler キャッシュにより token が見えないことがあるため、各リクエスト直前に付与する。
    /// </summary>
    public sealed class ApiClient
    {
        private readonly HttpClient _http;
        private readonly ITokenStore _tokens;

        public ApiClient(HttpClient http, ITokenStore tokens)
        {
            _http = http;
            _tokens = tokens;
        }

        public HttpClient Http => _http;

        public void ApplyBearer()
        {
            var token = _tokens.AccessToken;
            if (!string.IsNullOrWhiteSpace(token))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _http.DefaultRequestHeaders.Authorization = null;
            }
        }
    }
}
