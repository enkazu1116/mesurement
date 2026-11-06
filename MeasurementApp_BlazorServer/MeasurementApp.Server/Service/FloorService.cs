using MeasurementApp.Components.Pages;
using MeasurementApp.Models;
using Microsoft.AspNetCore.WebUtilities;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace MeasurementApp.Service
{
    /// <summary>
    /// 階層情報（Floor）用サービス
    /// </summary>
    public class FloorService
    {
        private readonly ApiClient _api;
        public FloorService(ApiClient api) => _api = api;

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

        public async Task<List<FloorViewModel>?> GetFloors(int buildingId)
        {
            List<FloorViewModel>? retModel;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage response;
                var url = QueryHelpers.AddQueryString(
                    "MFloors/floors-building",
                    "buildingId", buildingId.ToString()
                );
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retModel = await response.Content.ReadFromJsonAsync<List<FloorViewModel>>();
                return retModel;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }

        public async Task<HttpResponseMessage?> AddFloor(int buildingId, int floorNumber)
        {
            HttpResponseMessage response;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MFloors/add-floor",
                                    new Dictionary<string, string?>
                                    {
                                        ["buildingId"] = buildingId.ToString(),
                                        ["floorNumber"] = floorNumber.ToString(),
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                return response;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }

        public async Task<HttpResponseMessage?> EditFloor(FloorViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MFloors/edit-floor";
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

        // 末尾に複写
        public async Task<bool> CopyFloorAppend(int sourceFloorId, int newFloorNumber, bool copyRooms, bool renumberRooms)
        {
            HttpResponseMessage response;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MFloors/copy-floor-append",
                                    new Dictionary<string, string?>
                                    {
                                        ["sourceFloorId"] = sourceFloorId.ToString(),
                                        ["newFloorNumber"] = newFloorNumber.ToString(),
                                        ["copyRooms"] = copyRooms.ToString(),
                                        ["renumberRooms"] = renumberRooms.ToString(),
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return false;
            }

            return true;
        }

        // 途中に挿入して複写（anchor 以上を +1 でスライド）
        public async Task<bool> CopyFloorInsertBefore(int buildingId, int sourceFloorId, int newFloorNumber, int anchorFloorNumber, bool copyRooms, bool renumberRooms)
        {
            HttpResponseMessage response;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MFloors/copy-floor-append",
                                    new Dictionary<string, string?>
                                    {
                                        ["buildingId"] = buildingId.ToString(),
                                        ["sourceFloorId"] = sourceFloorId.ToString(),
                                        ["newFloorNumber"] = newFloorNumber.ToString(),
                                        ["anchorFloorNumber"] = anchorFloorNumber.ToString(),
                                        ["copyRooms"] = copyRooms.ToString(),
                                        ["renumberRooms"] = renumberRooms.ToString(),
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return false;
            }

            return true;
        }

        public async Task<HttpResponseMessage?> DeleteFloor(int floorId)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MFloors/delete-floor",
                                    "floorId", floorId.ToString()
                                );
                response = await _api.Http.PutAsync(url, null);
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

    }
}
