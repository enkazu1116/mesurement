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
    /// 間取り情報（FloorPlan）用サービス
    /// </summary>
    public class FloorPlanTemplateService
    {
        private readonly ApiClient _api;
        public FloorPlanTemplateService(ApiClient api) => _api = api;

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

        public async Task<List<FloorPlanViewModel>?> GetFloorPlanTemplates()
        {
            List<FloorPlanViewModel>? retModel = null;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = "MFloorPlanTemplates/floorplan-templates";
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retModel = await response.Content.ReadFromJsonAsync<List<FloorPlanViewModel>?>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return retModel;
        }

        public async Task<FloorPlanViewModel?> GetFloorPlanTemplate(int id)
        {
            FloorPlanViewModel? retModel = null;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "MFloorPlanTemplates/floorplan-template",
                    "id", id.ToString()
                );
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retModel = await response.Content.ReadFromJsonAsync<FloorPlanViewModel>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return retModel;
        }

        // 作成
        public async Task<FloorPlanViewModel?> AddFloorPlanTemplate(FloorPlanViewModel model)
        {
            HttpResponseMessage? response = null;
            FloorPlanViewModel? retModel = null;

            try
            {
                _api.ApplyBearer();
                model.InsertUser = string.Empty;
                model.UpdateUser = string.Empty;
                var url = "MFloorPlanTemplates/add-floorplantemplate";
                response = await _api.Http.PostAsJsonAsync(url, model);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retModel = (await response.Content.ReadFromJsonAsync<FloorPlanViewModel>())!;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return retModel;
        }


        public async Task<HttpResponseMessage?> EditFloorPlanTemplate(FloorPlanViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MFloorPlanTemplates/edit-floorplantemplate";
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


        public async Task<HttpResponseMessage> DeleteFloorPlanTemplate(int id)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                    "MFloorPlanTemplates/delete-floorplantemplate",
                    "id", id.ToString()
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
