using MeasurementApp.Service;
using Microsoft.AspNetCore.Mvc;

namespace MeasurementApp.Server.Controllers;

/// <summary>
/// WASM クライアント向けの IAP セッション確認エンドポイント。
/// パスワード認証は行わず、IAP アサーションヘッダの有無のみを検証する。
/// </summary>
[ApiController]
[Route("bff/auth")]
public sealed class BffAuthController : ControllerBase
{
    [HttpGet("session")]
    public IActionResult GetSession()
    {
        if (!Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var values)
            || string.IsNullOrWhiteSpace(values.ToString()))
        {
            return Unauthorized();
        }

        return Ok(new
        {
            userName = "IAP User",
            userRole = "ROLE_WORKER",
            token = "iap-session"
        });
    }
}
