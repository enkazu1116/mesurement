using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP 認証のエンドツーエンド疎通検証。
 * 実 HTTP で「拒否 → 許可 → パスワード廃止」を証明する。
 */
public sealed class IapSecurityE2eTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public IapSecurityE2eTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.SeedAdminAndCustomer();
    }

    /**
     * IAP 無しの業務 API は 401
     */
    [Fact]
    public async Task E2E_without_iap_jwt_returns_401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 署名不正な IAP JWT は 401
     */
    [Fact]
    public async Task E2E_tampered_iap_jwt_returns_401()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt() + "tamper";
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 未プロビジョニングユーザーの IAP JWT は 401
     */
    [Fact]
    public async Task E2E_unknown_user_iap_jwt_returns_401()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt(
            email: "nobody@example.com",
            loginHint: "nobody");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 正常な IAP JWT（password）で業務 API が 200 と顧客データを返す
     */
    [Fact]
    public async Task E2E_valid_password_iap_jwt_returns_customers()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt(provider: "password");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        Assert.True(doc.RootElement.GetArrayLength() >= 1);
        Assert.Equal("E2E顧客", doc.RootElement[0].GetProperty("name").GetString());
    }

    /**
     * Google IdP 経由の gcip でも業務 API に入れる
     */
    [Fact]
    public async Task E2E_valid_google_iap_jwt_returns_customers()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt(provider: "google.com");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /**
     * SAML IdP 経由の gcip でも業務 API に入れる
     */
    [Fact]
    public async Task E2E_valid_saml_iap_jwt_returns_customers()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt(provider: "saml.corp");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /**
     * OIDC IdP 経由の gcip でも業務 API に入れる
     */
    [Fact]
    public async Task E2E_valid_oidc_iap_jwt_returns_customers()
    {
        var client = _factory.CreateClient();
        var jwt = _factory.CreateValidIapJwt(provider: "oidc.corp");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt);

        var response = await client.GetAsync("/api/MCustomers");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /**
     * 旧パスワード認証は 410 でトークンを発行しない
     */
    [Fact]
    public async Task E2E_password_authenticate_is_gone()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/Users/authenticate", new
        {
            userName = "adminuser",
            password = "any-password"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
    }

    /**
     * ヘルスチェックは匿名のまま通る
     */
    [Fact]
    public async Task E2E_health_is_anonymous_ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
