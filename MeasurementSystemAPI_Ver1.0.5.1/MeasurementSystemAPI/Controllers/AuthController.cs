using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Policy;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpPost("authenticate")]
        public async Task<IActionResult> Authenticate([FromBody] LoginViewModel userParam)
        //public IActionResult Authenticate([FromBody] User userParam)
        {
            Log.LogCallRequest(this, _logger);

            var user = await _userService.Authenticate(userParam.UserName, userParam.Password);

            if (user == null)
            {
                _logger.LogTrace($"Fail:authenticate\tUsername or password is incorrect");
                return BadRequest(new { message = "Username or password is incorrect" });
            }

            _logger.LogTrace($"Success:authenticate\tuser:{userParam.UserName}");
            return Ok(user);
        }

    }
}
