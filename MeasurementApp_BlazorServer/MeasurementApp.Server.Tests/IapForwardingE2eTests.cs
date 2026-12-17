using System.Net;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace MeasurementApp.Server.Tests;

/**
 * Blazor → API 方向の IAP 転送 E2E（モック HTTP）
 */
public sealed class IapForwardingE2eTests
{
    /**
     * Circuit 相当のストアに入れた IAP JWT が、API 向けリクエストヘッダに載る
     */
    [Fact]
    public async Task E2E_blazor_forwards_iap_jwt_and_skips_password_auth()
    {
        var store = new IapAssertionStore();
        store.Set("e2e-iap-assertion-token");

        // LoginService はパスワード API を叩かずストアのみ見る
        var login = new LoginService(store);
        var session = await login.Login();
        Assert.NotNull(session);

        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"id":100,"code":"C-E2E","name":"E2E顧客"}]""")
            });
        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost/api/",
            })
            .Build();
        var api = new ApiClient(http, store, new HttpContextAccessor(), new GoogleIdTokenProvider(config), new InquiryContext());

        api.ApplyBearer();
        var response = await http.GetAsync("MCustomers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.EndsWith("/MCustomers", request.RequestUri!.AbsoluteUri);
        Assert.True(request.Headers.TryGetValues(IapAssertionStore.HeaderName, out var values));
        Assert.Equal("e2e-iap-assertion-token", Assert.Single(values));

        // パスワード認証エンドポイントは呼ばない
        Assert.DoesNotContain(
            handler.Requests,
            r => r.RequestUri!.AbsoluteUri.Contains("Users/authenticate", StringComparison.Ordinal));
    }
}
