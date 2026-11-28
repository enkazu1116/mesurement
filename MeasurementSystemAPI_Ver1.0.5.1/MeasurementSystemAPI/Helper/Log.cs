using Microsoft.AspNetCore.Mvc;

namespace MeasurementSystemAPI.Helper
{
    public static class Log
    {
        /// <summary>
        /// リクエストのログを記録（構造化 Information。OTLP / Cloud Logging に載せる）
        /// </summary>
        public static void LogCallRequest(ControllerBase ctrl, ILogger log)
        {
            var ip = ctrl.HttpContext.Connection.RemoteIpAddress?.ToString();
            var path = ctrl.HttpContext.Request.Path.Value;
            var query = ctrl.HttpContext.Request.QueryString.HasValue
                ? ctrl.HttpContext.Request.QueryString.Value
                : string.Empty;
            var method = ctrl.HttpContext.Request.Method;

            log.LogInformation(
                "API {Method} {Path}{Query} from {ClientIp}",
                method,
                path,
                query,
                ip);
        }
    }
}
