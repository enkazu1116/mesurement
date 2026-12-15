using MeasurementSystem.Domain.Identity;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using MeasurementSystemAPI.Security.Passwords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MUsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MUsersController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MUsersController(ApplicationDbContext context, ILogger<MUsersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MUsers/
        [HttpGet("users")]
        public async Task<ActionResult<List<UserDto>>> GetUsers()
        {
            Log.LogCallRequest(this, _logger);

            if (!User.IsInRole("admin"))
            {   // 管理者以外は情報取得不可
                return BadRequest("ユーザ情報を取得する権限がありません。");
            }

            var users = await _context.MUsers
            .Join(_context.MRoles, user => user.RoleId, role => role.Id, (user, role) => new { user, role })
            .Where(users => users.user.DeleteFlag == false)
            .OrderBy(users => users.user.Id)
            .Select(x => new UserDto
            {
                Id = x.user.Id,
                LoginId = x.user.LoginId,
                Name = x.user.Name,
                Role = x.role.Name,
            }).ToListAsync();

            if (users == null)
            {
                return NotFound();
            }

            return Ok(users);
        }

        // GET: api/MUsers/
        [HttpGet("user")]
        public async Task<ActionResult<List<UserDto>>> GetUser(int id)
        {
            Log.LogCallRequest(this, _logger);

            if (!User.IsInRole("admin"))
            {   // 管理者以外は情報取得不可
                return BadRequest("ユーザ情報を取得する権限がありません。");
            }

            var user = await _context.MUsers
            .Join(_context.MRoles, user => user.RoleId, role => role.Id, (user, role) => new { user, role })
            .Where(users => users.user.Id == id && users.user.DeleteFlag == false)
            .OrderBy(users => users.user.Id)
            .Select(x => new UserDto
            {
                Id = x.user.Id,
                LoginId = x.user.LoginId,
                Name = x.user.Name,
                Role = x.role.Name,
            }).FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound();
            }

            return Ok(user);
        }

        // POST: api/MUsers
        [HttpPost("add-user")]
        public async Task<ActionResult> AddUser(CreateUserDto model)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // 平文は境界で Read-Once 型に変換し、以降は DTO の文字列を使わない
                if (!PlainPassword.TryForNewPassword(model.Password, out var password, out var passwordError))
                {
                    return BadRequest(new ApiErrorResponse
                    {
                        Code = ApiErrorCodes.PasswordInvalid,
                        Message = passwordError
                    });
                }

                var exist = _context.MUsers
                    .Any(x => x.LoginId == model.LoginId && x.DeleteFlag == false);

                if (exist)
                {
                    return BadRequest(new ApiErrorResponse
                    {
                        Code = ApiErrorCodes.LoginIdDuplicate,
                        Message = "入力したログインIDは既に使用されています。"
                    });
                }

                if (string.IsNullOrEmpty(model.Role))
                {
                    model.Role = "ROLE_WORKER";
                }
                else if (model.Role == "管理者")
                {
                    model.Role = "ROLE_MANAGER";
                }
                else
                {
                    model.Role = "ROLE_WORKER";
                }

                var role = await _context.MRoles
                    .FirstOrDefaultAsync(r => r.Name == model.Role);

                if (role == null)
                {
                    return NotFound(new ApiErrorResponse
                    {
                        Code = "ROLE_NOT_FOUND",
                        Message = "権限情報が見つかりません。"
                    });
                }

                MUser addUser = new MUser
                {
                    LoginId = model.LoginId,
                    Name = model.Name,
                    Password = PasswordHasher.Hash(password),
                    RoleId = role.Id,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addUser);
                await _context.SaveChangesAsync();

                return Ok(new { Success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiErrorResponse
                {
                    Code = "ADD_USER_FAILED",
                    Message = ex.Message
                });
            }
        }

        // PUT: api/MUsers
        [HttpPut("edit-user")]
        public async Task<ActionResult<bool>> EditUser(EditUserDto model)
        {
            MUser? userTarget;
            MRole? role;

            try
            {
                Log.LogCallRequest(this, _logger);

                userTarget = await _context.MUsers
                .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                .FirstOrDefaultAsync();

                role = await _context.MRoles
                .Where(r => r.Name == model.Role)
                .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                return NotFound();
            }

            if (userTarget == null)
            {
                return NotFound();
            }

            if (role == null)
            {
                return NotFound();
            }

            if (String.IsNullOrEmpty(model.Name))
            {
                return BadRequest();
            }

            // 新しいパスワードが指定されたときだけ、境界で Read-Once 型に変換する
            PlainPassword? newPassword = null;
            if (!string.IsNullOrEmpty(model.NewPassword)
                && !PlainPassword.TryForNewPassword(model.NewPassword, out newPassword, out var passwordError))
            {
                return BadRequest(new ApiErrorResponse
                {
                    Code = ApiErrorCodes.PasswordInvalid,
                    Message = passwordError
                });
            }

            userTarget.LoginId = model.LoginId;
            userTarget.Name = model.Name;
            if (newPassword is not null)
            {
                userTarget.Password = PasswordHasher.Hash(newPassword);
            }
            userTarget.RoleId = role.Id;
            userTarget.UpdateDateTime = DateTime.Now;
            userTarget.UpdateUser = OperatorName;

            await _context.SaveChangesAsync();

            return Ok("success");
        }

        // PUT: api/MRooms/
        [HttpPut("delete-user")]
        public async Task<ActionResult<bool>> DeleteUser(EditUserDto model)
        {
            MUser? userTarget;
            try
            {
                Log.LogCallRequest(this, _logger);

                userTarget = await _context.MUsers
                .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                return NotFound();
            }

            if (userTarget == null)
            {
                return NotFound();
            }

            userTarget.DeleteFlag = true;
            DateTime dateTime = DateTime.Now;
            userTarget.UpdateDateTime = dateTime;
            userTarget.UpdateUser = OperatorName;

            await _context.SaveChangesAsync();

            return Ok("success");
        }

    }
}
