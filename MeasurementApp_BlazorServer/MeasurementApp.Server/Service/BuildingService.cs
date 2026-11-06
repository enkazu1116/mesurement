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
    /// 棟（Building）用サービス
    /// </summary>
    public class BuildingService
    {
        private readonly ApiClient _api;
        public BuildingService(ApiClient api) => _api = api;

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

        public async Task<List<BuildingViewModel>?> GetBuildings(int siteId)
        {
            List<BuildingViewModel>? retList = null;

            try
            {
                _api.ApplyBearer();
                HttpResponseMessage? response = null;
                var url = QueryHelpers.AddQueryString(
                    "MBuildings/buildings-site",
                    "siteId", siteId.ToString()
                );
                response = await _api.Http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                retList = await response.Content.ReadFromJsonAsync<List<BuildingViewModel>>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return retList;
        }

        public async Task<HttpResponseMessage?> AddBuilding(int siteId, int buildingNumber, string buildingName)
        {
            HttpResponseMessage? response = null;

            if (string.IsNullOrEmpty(buildingName))
            {
                buildingName = "";
            }

            try
            {

                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MBuildings/add-building",
                                    new Dictionary<string, string?>
                                    {
                                        ["siteId"] = siteId.ToString(),
                                        ["buildingNumber"] = buildingNumber.ToString(),
                                        ["buildingName"] = buildingName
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

        public async Task<HttpResponseMessage?> EditBuilding(BuildingViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = "MBuildings/edit-building";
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
        /// 複写（末尾に複写）
        /// </summary>
        /// <param name="buildingId"></param>
        /// <param name="sourceBuildingId"></param>
        /// <param name="newBuildingNumber"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> CopyBuildingAppend(int sourceBuildingId, int newBuildingNumber, string newBuildingName)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MBuildings/copy-building-append",
                                    new Dictionary<string, string?>
                                    {
                                        ["sourceBuildingId"] = sourceBuildingId.ToString(),
                                        ["newBuildingNumber"] = newBuildingNumber.ToString(),
                                        ["newBuildingName"] = newBuildingName
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;
        }

        /// <summary>
        /// 複写（指定した棟の前に複写挿入）
        /// </summary>
        /// <param name="sourceBuildingId"></param>
        /// <param name="newBuildingNumber"></param>
        /// <param name="anchorBuildingNumber"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> CopyBuildingInsertBefore(int sourceBuildingId, int newBuildingNumber, int anchorBuildingNumber, string newBuildingName)
        {
            HttpResponseMessage? response = null;

            try
            {

                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MBuildings/copy-building-insertbefore",
                                    new Dictionary<string, string?>
                                    {
                                        ["sourceBuildingId"] = sourceBuildingId.ToString(),
                                        ["newBuildingNumber"] = newBuildingNumber.ToString(),
                                        ["anchorBuildingNumber"] = anchorBuildingNumber.ToString(),
                                        ["newBuildingName"] = newBuildingName,
                                    }
                                );
                response = await _api.Http.PostAsync(url, null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return response;
        }

        public async Task<HttpResponseMessage?> DeleteBuilding(int buildingId)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = QueryHelpers.AddQueryString(
                                    "MBuildings/delete-building",
                                    "buildingId", buildingId.ToString()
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
