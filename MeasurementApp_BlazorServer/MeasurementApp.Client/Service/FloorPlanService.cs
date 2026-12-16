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
    public class FloorPlanService
    {
        private readonly ApiClient _api;
        public FloorPlanService(ApiClient api) => _api = api;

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

        public async Task<FloorPlanViewModel?> GetFloorPlans(int roomId)
        {
            FloorPlanViewModel? retModel = null;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "MFloorPlan/floorplans-room",
                    "roomId", roomId.ToString()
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

        public async Task<HttpResponseMessage?> EditWindowNumber(FloorPlanViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MFloorPlan/edit-floorplan";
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
