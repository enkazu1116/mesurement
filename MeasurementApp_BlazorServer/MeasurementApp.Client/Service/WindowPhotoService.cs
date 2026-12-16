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
    public class WindowPhotoService
    {
        private readonly ApiClient _api;
        public WindowPhotoService(ApiClient api) => _api = api;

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
        public async Task<List<WindowPhotoViewModel>?> GetWindowPhotos(int windowNumberId)
        {
            List<WindowPhotoViewModel>? result;

            try
            {

                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "WindowPhoto/get-windowphotos",
                    "windowNumberId", windowNumberId.ToString()
                );
                response = await _api.Http.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    result = await response.Content.ReadFromJsonAsync<List<WindowPhotoViewModel>>();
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
        public async Task<HttpResponseMessage?> AddWindowPhoto(WindowPhotoViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "WindowPhoto/add-windowphoto";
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
        /// 削除
        /// </summary>
        /// <param name="models"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> DeleteWindowPhotos(List<WindowPhotoViewModel> models)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "WindowPhoto/delete-windowphotos";
                response = await _api.Http.PostAsJsonAsync(url, models);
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
