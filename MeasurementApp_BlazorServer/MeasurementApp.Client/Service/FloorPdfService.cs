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
    /// 階層PDF情報（FloorPdf）用サービス
    /// </summary>
    public class FloorPdfService
    {
        private readonly ApiClient _api;
        public FloorPdfService(ApiClient api) => _api = api;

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

        public async Task<HttpResponseMessage?> GetFloorPdfs(int floorId)
        {
            List<FloorPdfViewModel>? retModel;

            try
            {

                _api.ApplyBearer();
                HttpResponseMessage response;
                var url = $"MFloorPdfs/{floorId}/pdf";
                response = await _api.Http.GetAsync(url);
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

        public async Task<string?> GetFloorPdfUrl(int floorId)
        {
            string? retUrl;

            try
            {

                _api.ApplyBearer();
                HttpResponseMessage response;
                var url = QueryHelpers.AddQueryString(
                    "MFloorPdfs/pdf-url",
                    "floorId", floorId.ToString()
                );

                retUrl = await _api.Http.GetStringAsync(url);
                if (string.IsNullOrEmpty(retUrl))
                {
                    throw (new Exception("PDFのURLが取得できませんでした。"));
                }

                return retUrl;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return null;
            }
        }

        public async Task<HttpResponseMessage?> UploadFloorPdf(MultipartFormDataContent content)
        {
            HttpResponseMessage? response = null;

            try
            {
                _api.ApplyBearer();
                var url = "MFloorPdfs/upload-pdf";
                response = await _api.Http.PostAsync(url, content);
                if (response != null && !response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw (new Exception(error));
                }

                return response;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                throw (new Exception(ex.Message));
            }
        }


    }
}
