using System.Net.Http.Json;
using MeasurementApp.Models;

namespace MeasurementApp.Service
{
    /// <summary>
    /// ログイン用サービス（BFF の IAP セッション確認のみ。パスワードは扱わない）
    /// </summary>
    public sealed class LoginService
    {
        private readonly HttpClient _http;

        public int ErrCode;

        public LoginService(HttpClient http)
        {
            _http = http;
        }

        /**
         * BFF 経由で IAP セッションを確認する。
         * 旧パスワード認証 API へは POST しない。
         */
        public async Task<LoginViewModel?> Login(LoginViewModel? unused = null)
        {
            ErrCode = 0;
            using var response = await _http.GetAsync("bff/auth/session");
            if (!response.IsSuccessStatusCode)
            {
                ErrCode = (int)response.StatusCode;
                return null;
            }

            return await response.Content.ReadFromJsonAsync<LoginViewModel>();
        }
    }
}
