using MeasurementApp.Models.Dto;
using System;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// 権限取得用サービス
    /// </summary>
    public class RoleService
    {
        private readonly ApiClient _api;
        public RoleService(ApiClient api) => _api = api;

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
        /// <returns></returns>
        public async Task<List<RoleDto>?> GetRoles()
        {
            List<RoleDto>? result = null;

            try
            {
                
                _api.ApplyBearer();
HttpResponseMessage? response = null;
                var url = "MRoles/roles";
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                result = await response.Content.ReadFromJsonAsync<List<RoleDto>?>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return result;
        }
    }
}
