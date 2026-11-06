using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MeasurementSystemAPI.Helper
{
    public static class Log
    {
        /// <summary>
        /// リクエストのログを記録
        /// </summary>
        /// <param name="ctrl"></param>
        /// <param name="log"></param>
        public static void LogCallRequest(ControllerBase ctrl, ILogger log)
        {
            var ip = ctrl.HttpContext.Connection.RemoteIpAddress;
            var path = ctrl.HttpContext.Request.Path;
            var query = ctrl.HttpContext.Request.QueryString;
            log.LogTrace($"Call:{path}{query}\tclientIp:{ip}");
        }
    }
}
