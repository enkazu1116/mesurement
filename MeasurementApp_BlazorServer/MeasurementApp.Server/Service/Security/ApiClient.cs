using System.Net.Http.Headers;

namespace MeasurementApp.Service
{
    /// <summary>
    /// Blazor Server向け：IAP JWT を WebAPI へ転送するためのラッパー。
    /// 旧 Bearer（Users/authenticate 発行 JWT）は使わない。
    /// </summary>
    public sealed class ApiClient
    {
        private readonly HttpClient _http;
        private readonly IapAssertionStore _iap;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly GoogleIdTokenProvider _idTokens;

        public ApiClient(
            HttpClient http,
            IapAssertionStore iap,
            IHttpContextAccessor httpContextAccessor,
            GoogleIdTokenProvider idTokens)
        {
            _http = http;
            _iap = iap;
            _httpContextAccessor = httpContextAccessor;
            _idTokens = idTokens;
        }

        public HttpClient Http => _http;

        /**
         * 送信直前に Cloud Run invoker 用 ID トークンと IAP アサーションを付与する
         */
        public void ApplyBearer()
        {
            _http.DefaultRequestHeaders.Authorization = null;
            _http.DefaultRequestHeaders.Remove(IapAssertionStore.HeaderName);

            var googleToken = _idTokens.GetIdToken();
            if (!string.IsNullOrWhiteSpace(googleToken))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", googleToken);
            }

            var jwt = ResolveAssertion();
            if (!string.IsNullOrWhiteSpace(jwt))
            {
                _http.DefaultRequestHeaders.TryAddWithoutValidation(
                    IapAssertionStore.HeaderName,
                    jwt);
            }
        }

        private string? ResolveAssertion()
        {
            if (_iap.HasAssertion)
            {
                return _iap.Assertion;
            }

            var http = _httpContextAccessor.HttpContext;
            if (http is not null
                && http.Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var values))
            {
                var header = values.ToString();
                if (!string.IsNullOrWhiteSpace(header))
                {
                    _iap.Set(header);
                    return header;
                }
            }

            return null;
        }
    }
}
