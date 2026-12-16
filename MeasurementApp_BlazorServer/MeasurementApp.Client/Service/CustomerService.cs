using MeasurementApp.Components.Pages;
using MeasurementApp.Models;
using Microsoft.AspNetCore.WebUtilities;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// 顧客（Customer）用サービス
    /// </summary>
    public class CustomerService
    {
        private readonly ApiClient _api;
        public CustomerService(ApiClient api) => _api = api;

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

        public async Task<List<CustomerViewModel>?> GetCustomers()
        {
            List<CustomerViewModel>? retList = null;

            try
            {
                _api.ApplyBearer();
                var url = "MCustomers";
                HttpResponseMessage? response = null;
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retList = await response.Content.ReadFromJsonAsync<List<CustomerViewModel>>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return retList;
        }


        // 追加
        public async Task<HttpResponseMessage?> AddCustomer(string customerCode, string customerName)
        {
            HttpResponseMessage? response = null;

            if (string.IsNullOrEmpty(customerName))
            {
                customerName = "";
            }

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MCustomers/add-customer",
                                    new Dictionary<string, string?>
                                    {
                                        ["customerCode"] = customerCode ?? "",
                                        ["customerName"] = customerName,
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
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

        // 編集
        public async Task<HttpResponseMessage?> EditCustomer(CustomerViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MCustomers/edit-customer";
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

        // 削除
        public async Task<HttpResponseMessage?> DeleteCustomer(int customerId)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MCustomers/delete-customer",
                                    "id", customerId.ToString()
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
