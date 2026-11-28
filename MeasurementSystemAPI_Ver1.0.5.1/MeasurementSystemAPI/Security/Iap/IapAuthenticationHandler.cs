using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MeasurementSystemAPI.Security.Iap;

/**
 * x-goog-iap-jwt-assertion を検証し、アプリユーザー ClaimsPrincipal を作る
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

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(IapJwtValidator.AssertionHeaderName, out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var jwt = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(jwt))
        {
            return AuthenticateResult.Fail("missing_iap_jwt");
        }

        var auth = await _authenticator.AuthenticateAsync(jwt, Context.RequestAborted);
        if (!auth.Succeeded || auth.User is null || auth.Identity is null)
        {
            return AuthenticateResult.Fail(auth.Error ?? "iap_auth_failed");
        }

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

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
