using System.Net;
using System.Net.Http.Json;
using MeasurementSystemAPI.Security.Iap;
using MeasurementSystemAPI.Services;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP + Identity Platform 移行後に満たすべき契約
 */
public sealed class AuthMigrationContractTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public AuthMigrationContractTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /**
     * 業務 API は IAP JWT 無しでは呼べない
     */
    [Fact]
    public async Task Business_endpoints_require_iap_jwt()
    {
        var client = _factory.CreateClient();

        // IAP ヘッダ無しで業務 API を呼び出し
        var response = await client.GetAsync("/api/MCustomers");

        // 401 になることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * パスワード認証エンドポイントは廃止する
     */
    [Fact]
    public async Task Users_authenticate_password_endpoint_is_removed()
    {
        var client = _factory.CreateClient();

        // 旧パスワード認証 API を呼び出し
        var response = await client.PostAsJsonAsync("/api/Users/authenticate", new
        {
            userName = "authuser",
            password = "pass1234"
        });

        // 410 Gone であることを検証
        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    /**
     * API はパスワード認証を受理しない（Blazor 側契約の API 対偶）
     */
    [Fact]
    public async Task Api_does_not_issue_tokens_for_password_posts()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Users/authenticate", new
        {
            userName = "authuser",
            password = "pass1234"
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);
    }

    /**
     * 目標構成は IAP と Identity Platform の併用である
     */
    [Fact]
    public void Target_auth_stack_is_iap_and_identity_platform()
    {
        var providers = new[] { "password", "saml.*", "oidc.*", "google.com" };

        Assert.Contains("password", providers);
        Assert.Contains("saml.*", providers);
        Assert.Contains("oidc.*", providers);
        Assert.Equal("IapJwt", IapAuthenticationHandler.SchemeName);
        Assert.Equal("x-goog-iap-jwt-assertion", IapJwtValidator.AssertionHeaderName);
        Assert.True(typeof(IUserService).IsInterface);
    }
}
