using System.Diagnostics;
using System.Security.Claims;
using System.Text.Encodings.Web;
using MeasurementSystemAPI.Security.Iap.Jwt;
using MeasurementSystemAPI.Security.Iap.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MeasurementSystemAPI.Security.Iap.Authentication;

/**
 * x-goog-iap-jwt-assertionを検証
 * アプリユーザーのClaimsPrincipalを作る
 */
public sealed class IapAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "IapJwt";

    private readonly AppUserAuthenticator _authenticator;

    public IapAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppUserAuthenticator authenticator)
        : base(options, logger, encoder)
    {
        _authenticator = authenticator;
    }

    /**
     * tokenを取得し、JWTからClaimを作成して、プリンシパルの生成・認証情報の返却を行う　
     */
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(IapJwtValidator.AssertionHeaderName, out var headerValues))
        {
            // 正しいトークンが取得できない場合は、認証を行わない
            return AuthenticateResult.NoResult();
        }

        // トークンを取得し、ヘッダーが空の場合は、エラー出力
        var jwt = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(jwt))
        {
            return AuthenticateResult.Fail("missing_iap_jwt");
        }

        // JWT/コンテキストを検証し、認証情報を取得
        var auth = await _authenticator.AuthenticateAsync(jwt, Context.RequestAborted);
        if (!auth.Succeeded || auth.User is null || auth.Identity is null)
        {
            return AuthenticateResult.Fail(auth.Error ?? "iap_auth_failed");
        }

        // 認証情報をClaimsに追加
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, auth.User.UserId.ToString()),
            new(ClaimTypes.Name, auth.User.DisplayName),
            new(ClaimTypes.Role, auth.User.Role),
            new("login_id", auth.User.LoginId),
            new("iap_sub", auth.Identity.Subject),
            new("sign_in_provider", auth.Identity.SignInProvider),
        };
        if (!string.IsNullOrWhiteSpace(auth.Identity.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, auth.Identity.Email));
        }

        // 問い合わせ対応用に、内部ユーザー ID とロールをリクエストのスパンに載せる
        // （メールアドレスや表示名などの個人情報は載せない）
        Activity.Current?.SetTag("enduser.id", auth.User.UserId.ToString());
        Activity.Current?.SetTag("enduser.role", auth.User.Role);

        // ClaimsIdentityを作成し、ClaimsPrincipalを作成
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);

        // AuthenticationTicketを作成し、認証情報を返す
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    /**
     * 未認証時の Challenge（401）
     */
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    /**
     * 認証済みだが権限不足のとき（403）
     */
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
