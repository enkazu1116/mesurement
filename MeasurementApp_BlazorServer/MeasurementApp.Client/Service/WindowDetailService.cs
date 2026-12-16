using MeasurementApp.Components.Pages;
using MeasurementApp.Models.Dto;
using Microsoft.AspNetCore.WebUtilities;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// 窓詳細情報（WindowDetail）用サービス
    /// </summary>
    public class WindowDetailService
    {
        private readonly ApiClient _api;
        public WindowDetailService(ApiClient api) => _api = api;

        public long XPage;
        public long XPerPage;
        public long XTotal;
        public HttpClientHandler GetInsecureHandler()
        {
            HttpClientHandler handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                if (cert.Issuer.Equals("CN=localhost"))
                    return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            };
            return handler;
        }

        /// <summary>
        /// 取得
        /// </summary>
        /// <param name="windowId"></param>
        /// <returns></returns>
        public async Task<WindowDetailDto?> GetWindowDetail(int windowId)
        {
            WindowDetailDto? result = null;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;

                var url = QueryHelpers.AddQueryString(
                    "WindowDetail/getwindowdetail",
                    "windowNumberId", windowId.ToString()
                );
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                result = await response.Content.ReadFromJsonAsync<WindowDetailDto>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// 編集
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> EditWindowDetail(WindowDetailDto model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "WindowDetail/edit-windowdetail";
                response = await _api.Http.PutAsJsonAsync(url, model);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;
        }
    }
}
