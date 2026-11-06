using MeasurementApp.Models;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// ログイン認証用サービス（Blazor Server用：DIのみ）
    /// </summary>
    public sealed class LoginService
    {
        private readonly HttpClient _client;
        private readonly ITokenStore _tokens;
        private readonly AuthTokenStore _authTokenStore;

        private static readonly JsonSerializerOptions _serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        public int ErrCode;

        // ★DIのみ（Program.cs の HttpClient("Api") が注入される前提）
        public LoginService(HttpClient http, ITokenStore tokens, AuthTokenStore authTokenStore)
        {
            _client = http;
            _tokens = tokens;
            _authTokenStore = authTokenStore;
        }

        /// <summary>
        /// ログイン（成功するとTokenStoreにセット）
        /// </summary>
        public async Task<LoginViewModel?> Login(LoginViewModel param)
        {
            param.Token = string.Empty;

            try
            {
                var json = JsonSerializer.Serialize(param, _serializerOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync("Users/authenticate", content);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"Response.Statuscode:{response.StatusCode}");
                    Debug.WriteLine($"Response.Content:{error}");
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<LoginViewModel>();
                if (result is null || string.IsNullOrWhiteSpace(result.Token))
                    throw new Exception("認証エラー（Tokenが空）");

                _tokens.Set(result.Token); // ★ここが効けば Bearer token exists: True になる
                await _authTokenStore.SetTokenAsync(result.Token);
                return result;
            }
            catch (Exception ex)
            {
                ErrCode = ex.HResult;
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }
    }
}
