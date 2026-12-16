using MeasurementApp.Components.Pages;
using MeasurementApp.Models;
using Microsoft.AspNetCore.WebUtilities;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// 窓番情報（WindowNumber）用サービス
    /// </summary>
    public class WindowNumberTemplateService
    {
        private readonly ApiClient _api;
        public WindowNumberTemplateService(ApiClient api) => _api = api;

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
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<WindowNumberViewModel?> GetWindowNumberTemplate(int id)
        {
            WindowNumberViewModel? result;

            try
            {

                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "MWindowNumberTemplates/get-windownumbertemplate",
                    "id", id.ToString()
                );
                response = await _api.Http.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    result = await response.Content.ReadFromJsonAsync<WindowNumberViewModel>();
                    return result;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"Response.Statuscode:{response.StatusCode}");
                    Debug.WriteLine($"Response.Content:{error}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 追加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> AddWindowNumberTemplate(List<WindowNumberViewModel> model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "MWindowNumberTemplates/add-windownumbertemplate";
                response = await _api.Http.PostAsJsonAsync(url, model);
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

        /// <summary>
        /// 編集
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> EditWindowNumberTemplate(List<WindowNumberViewModel> model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "MWindowNumberTemplates/edit-windownumbertemplate";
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
