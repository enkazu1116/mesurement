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
    /// 現場情報（Site）用サービス
    /// </summary>
    public class SiteService
    {
        private readonly ApiClient _api;
        public SiteService(ApiClient api) => _api = api;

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
        /// <param name="customerId"></param>
        /// <returns></returns>
        public async Task<List<SiteViewModel>?> GetSites(int customerId)
        {
            List<SiteViewModel>? result;

            try
            {

                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "MSites/sites-customer",
                    "customerId", customerId.ToString()
                );
                response = await _api.Http.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    result = await response.Content.ReadFromJsonAsync<List<SiteViewModel>>();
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
        /// <param name="customerId"></param>
        /// <param name="siteCode"></param>
        /// <param name="siteName"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> AddSite(int customerId, string? siteCode, string siteName)
        {
            HttpResponseMessage? result = null;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MSites/add-site",
                                    new Dictionary<string, string?>
                                    {
                                        ["customerId"] = customerId.ToString(),
                                        ["siteCode"] = siteCode ?? "",
                                        ["siteName"] = siteName,
                                    }
                                );
                result = await _api.Http.PostAsync(url, null);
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
        public async Task<HttpResponseMessage?> EditSite(SiteViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "MSites/edit-site";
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

        /// <summary>
        /// 削除
        /// </summary>
        /// <param name="siteId"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> DeleteSite(int siteId)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MSites/delete-site",
                                    "id", siteId.ToString()
                                );
                response = await _api.Http.PutAsync(url, null);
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
