using MeasurementApp.Models.Dto;
using System;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// ユーザ情報（User）用サービス
    /// </summary>
    public class UserService
    {
        private readonly ApiClient _api;
        public UserService(ApiClient api) => _api = api;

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

        public async Task<List<UserDto>?> GetUsers()
        {
            List<UserDto>? retList;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = "MUsers/users";
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retList = await response.Content.ReadFromJsonAsync<List<UserDto>>();
                return retList;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }

        public async Task<HttpResponseMessage?> AddUser(CreateUserDto model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MUsers/add-user";
                response = await _api.Http.PostAsJsonAsync(url, model);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;
        }

        public async Task<HttpResponseMessage?> EditUser(EditUserDto model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MUsers/edit-user";
                response = await _api.Http.PutAsJsonAsync(url, model);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;

        }

        public async Task<HttpResponseMessage?> DeleteUser(EditUserDto model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MUsers/delete-user";
                response = await _api.Http.PutAsJsonAsync(url, model);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;
        }

    }
}
