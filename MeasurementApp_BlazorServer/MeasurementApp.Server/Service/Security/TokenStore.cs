// Security/TokenStore.cs
using System.IdentityModel.Tokens.Jwt;

public sealed class TokenStore : ITokenStore
{
    private readonly JwtSecurityTokenHandler _handler = new();
    public string? AccessToken { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public event Action? TokenChanged;

    public void Set(string token, DateTimeOffset? expiresAt = null)
    {
        AccessToken = token;

        // 期限が未指定ならJWTのexpから推定（expは秒のUnixTime）
        if (expiresAt == null)
        {
            try
            {
                var jwt = _handler.ReadJwtToken(token);
                var exp = jwt.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
                if (long.TryParse(exp, out var seconds))
                    ExpiresAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
            }
            catch { ExpiresAt = null; }
        }
        else ExpiresAt = expiresAt;

        TokenChanged?.Invoke();
    }

    public void Clear()
    {
        AccessToken = null;
        ExpiresAt = null;
        TokenChanged?.Invoke();
    }
}
