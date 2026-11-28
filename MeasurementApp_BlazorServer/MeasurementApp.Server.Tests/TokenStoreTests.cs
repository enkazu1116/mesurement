using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementApp.Server.Tests;

public sealed class TokenStoreTests
{
    public static IEnumerable<object[]> SetAndClearCases =>
        TokenStoreCases.SetAndClear.Select(testCase => new object[] { testCase });

    /**
     * テストケースを使用し、トークンの保持を検証する
     */
    [Theory]
    [MemberData(nameof(SetAndClearCases))]
    public void Set_uses_shared_cases_and_keeps_token(TokenStoreCase testCase)
    {
        var store = new TokenStore();
        var changed = 0;
        store.TokenChanged += () => changed++;

        // TokenStore にトークンを設定
        store.Set(testCase.Token);

        // 保持結果を検証
        Assert.Equal(testCase.ExpectTokenPresent, !string.IsNullOrWhiteSpace(store.AccessToken));
        Assert.Equal(testCase.Token, store.AccessToken);
        Assert.Equal(1, changed);

        // TokenStore をクリア
        store.Clear();

        // クリア結果を検証
        Assert.Null(store.AccessToken);
        Assert.Null(store.ExpiresAt);
        Assert.Equal(2, changed);
    }

    /**
     * JWT の exp から有効期限を推定できる
     */
    [Fact]
    public void Set_reads_expiry_from_jwt_exp_claim()
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(30);
        var token = CreateJwt(expiresAt);
        var store = new TokenStore();

        // TokenStore に JWT を設定
        store.Set(token);

        // exp から推定した期限を検証
        Assert.NotNull(store.ExpiresAt);
        Assert.InRange(
            store.ExpiresAt!.Value.ToUnixTimeSeconds(),
            expiresAt.ToUnixTimeSeconds() - 1,
            expiresAt.ToUnixTimeSeconds() + 1);
    }

    private static string CreateJwt(DateTimeOffset expiresAt)
    {
        var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes("blazor-test-secret-key-32bytes-min!!"));
        var jwt = new JwtSecurityToken(
            claims: new[] { new Claim(ClaimTypes.NameIdentifier, "1") },
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
