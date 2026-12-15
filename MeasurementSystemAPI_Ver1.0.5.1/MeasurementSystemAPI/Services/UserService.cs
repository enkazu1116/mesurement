using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MeasurementSystem.Domain.Identity;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Security.Passwords;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Services
{
    public interface IUserService
    {
        Task<LoginViewModel?> Authenticate(string username, PlainPassword password);
    }

    public class UserService : IUserService
    {
        private readonly AppSettings _appSettings;
        private readonly ApplicationDbContext _context;

        public UserService(IOptions<AppSettings> appSettings, ApplicationDbContext context)
        {
            _appSettings = appSettings.Value;
            _context = context;
        }

        public async Task<LoginViewModel?> Authenticate(string username, PlainPassword password)
        {
            ArgumentNullException.ThrowIfNull(password);

            var user = await _context.MUsers
                .SingleOrDefaultAsync(x => x.LoginId == username && !x.DeleteFlag);
            if (user is null)
            {
                // ユーザーが存在しなくても、受け取った平文は使い切る
                password.Consume();
                return null;
            }

            if (!PasswordHasher.Verify(password, user.Password))
            {
                return null;
            }

            var role = await _context.MRoles
                .SingleOrDefaultAsync(x => x.Id == user.RoleId);
            if (role == null)
            {
                return null;
            }

            // JWT に必要なクレームを積む
            var claims = new List<Claim>
            {
                // 認可に便利な標準クレーム
                new(ClaimTypes.NameIdentifier, user.Id.ToString()), // 数値ID
                new(ClaimTypes.Name, user.Name ?? user.LoginId),    // 表示名
                new(ClaimTypes.Role, role.Name == "ROLE_MANAGER" ? "admin" : "worker") // これが [Authorize(Roles="xxx")] に使われる
                // 必要なら組織IDなどを追加
                // new("orgId", user.OrgId.ToString())
            };

            var keyBytes = Encoding.ASCII.GetBytes(_appSettings.Secret);
            var signingKey = new SymmetricSecurityKey(keyBytes);
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            // 返却モデル（必要ならユーザー名/ロールも含める）
            var ret = new LoginViewModel
            {
                Token = jwt,
                UserName = user.Name,
                UserRole = role.Name,
            };

            // 安全のためメモリ上の平文パスワードは空に
            user.Password = string.Empty;

            return ret;
        }
    }
}
