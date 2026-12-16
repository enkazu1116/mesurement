namespace MeasurementApp.Service
{
    /// <summary>
    /// Blazor WebAssembly 用 API クライアント。
    /// 同一オリジンの BFF プロキシ（/bff/api/）へ送信し、認証ヘッダ付与は BFF 側で行う。
    /// </summary>
    public sealed class ApiClient
    {
        private readonly HttpClient _http;

        public ApiClient(HttpClient http)
        {
            _http = http;
        }

        public HttpClient Http => _http;

        /// <summary>
        /// 既存サービスとの互換メソッド。WASM + BFF 構成では BFF 側で IAP / ID トークンを付与する。
        /// </summary>
        public void ApplyBearer()
        {
        }
    }
}
