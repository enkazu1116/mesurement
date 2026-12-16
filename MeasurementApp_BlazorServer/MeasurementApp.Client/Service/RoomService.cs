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
    /// 部屋情報（Room）用サービス
    /// </summary>
    public class RoomService
    {
        private readonly ApiClient _api;
        public RoomService(ApiClient api) => _api = api;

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
        /// 追加
        /// </summary>
        /// <param name="floorId"></param>
        /// <param name="roomNumber"></param>
        /// <returns></returns>
        public async Task<RoomViewModel?> AddRoom(int floorId, int roomNumber, int templateId = 39)
        {
            HttpResponseMessage? response = null;
            RoomViewModel? createdRoom = null;

            try
            {
                
                _api.ApplyBearer();
var url = QueryHelpers.AddQueryString(
                    "MRooms/add-room",
                    new Dictionary<string, string?>
                    {
                        ["floorId"] = floorId.ToString(),
                        ["roomNumber"] = roomNumber.ToString(),
                        ["floorPlanTemplateId"] = templateId.ToString(),
                    }
                );
                response = await _api.Http.PostAsync(url, null);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw(new Exception(error));
                }

                createdRoom = await response.Content.ReadFromJsonAsync<RoomViewModel>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
            }

            return createdRoom;
        }

        /// <summary>
        /// 挿入（指定した部屋の前に挿入）
        /// </summary>
        /// <param name="floorId"></param>
        /// <param name="insertRoomNumber"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> InsertRoomBefore(int floorId, int insertRoomNumber, int templateId = 39)
        {
            HttpResponseMessage? response = null;

            try
            {
                
                _api.ApplyBearer();
var url = QueryHelpers.AddQueryString(
                    "MRooms/add-room",
                    new Dictionary<string, string?>
                    {
                        ["floorId"] = floorId.ToString(),
                        ["insertRoomNumber"] = insertRoomNumber.ToString(),
                        ["floorPlanTemplateId"] = templateId.ToString(),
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
        /// 複写（末尾に複写）
        /// </summary>
        /// <param name="floorId"></param>
        /// <param name="sourceRoomId"></param>
        /// <param name="newRoomNumber"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> CopyRoomAppend(int floorId, int sourceRoomId, int newRoomNumber)
        {
            HttpResponseMessage? response = null;

            try
            {
                 
                _api.ApplyBearer();
var url = QueryHelpers.AddQueryString(
                    "MRooms/copy-room-append",
                    new Dictionary<string, string?>
                    {
                        ["floorId"] = floorId.ToString(),
                        ["sourceRoomId"] = sourceRoomId.ToString(),
                        ["newRoomNumber"] = newRoomNumber.ToString(),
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
        /// 複写（指定した部屋の前に複写挿入）
        /// </summary>
        /// <param name="floorId"></param>
        /// <param name="sourceRoomId"></param>
        /// <param name="newRoomNumber"></param>
        /// <param name="anchorRoomNumber"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> CopyRoomInsertBefore(int floorId, int sourceRoomId, int newRoomNumber, int anchorRoomNumber)
        {
            HttpResponseMessage? response = null;

            try
            {
                 
                _api.ApplyBearer();
var url = QueryHelpers.AddQueryString(
                    "MRooms/copy-room-insertbefore",
                    new Dictionary<string, string?>
                    {
                        ["floorId"] = floorId.ToString(),
                        ["sourceRoomId"] = sourceRoomId.ToString(),
                        ["newRoomNumber"] = newRoomNumber.ToString(),
                        ["anchorRoomNumber"] = anchorRoomNumber.ToString(),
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
        /// 削除
        /// </summary>
        /// <param name="roomId"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage?> DeleteRoom(int roomId)
        {
            HttpResponseMessage? response = null;

            try
            {
                
                _api.ApplyBearer();
var url = QueryHelpers.AddQueryString(
                    "MRooms/delete-room",
                    "roomId", roomId.ToString()
                );
                response = await _api.Http.PutAsync(url, null);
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
        public async Task<HttpResponseMessage?> EditRoom(RoomViewModel model)
        {
            HttpResponseMessage? response = null;

            try
            {
                
                _api.ApplyBearer();
var url = "MRooms/edit-room";
                response = await _api.Http.PutAsJsonAsync(url, model);
                if (!response.IsSuccessStatusCode)
                {
                    var error = response.StatusCode + ":" + await response.Content.ReadAsStringAsync();
                    throw(new Exception(error));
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
