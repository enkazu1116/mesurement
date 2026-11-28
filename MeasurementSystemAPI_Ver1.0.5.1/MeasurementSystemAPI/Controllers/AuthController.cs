using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeasurementSystemAPI.Controllers
{
    /**
     * 旧パスワード認証エンドポイント。
     * IAP + Identity Platform 移行後は廃止（410 Gone）。
     */
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly ILogger<UsersController> _logger;

        public UsersController(ILogger<UsersController> logger)
        {
            _logger = logger;
        }

        /**
         * パスワード認証は廃止。IAP 経由で認証すること。
         */
        [AllowAnonymous]
        [HttpPost("authenticate")]
        public IActionResult Authenticate()
        {
            _logger.LogWarning("Rejected password authenticate; use IAP + Identity Platform.");
            return StatusCode(StatusCodes.Status410Gone, new
            {
                message = "Password authentication has been removed. Sign in via IAP / Identity Platform."
            });
        }
    }
}
