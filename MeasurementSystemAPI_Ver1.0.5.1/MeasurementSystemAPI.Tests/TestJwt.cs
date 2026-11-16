using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Tests;

internal static class TestJwt
{
    public const string Secret = "integration-test-secret-key-32bytes-minimum";

    public static string ForWorker(int userId = 1) => ForWorker(userId.ToString());

    public static string ForWorker(string userId)
    {
        return CreateToken(userId, "worker");
    }

    public static string ForAdmin(int userId = 1)
    {
        return CreateToken(userId.ToString(), "admin");
    }

    private static string CreateToken(string userId, string roleName)
    {
        var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Secret));
        var token = new JwtSecurityToken(
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, "integration-worker"),
                new Claim(ClaimTypes.Role, roleName)
            },
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
