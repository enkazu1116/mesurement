using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace MeasurementApp.Server.Tests;

public sealed class IapAssertionStoreTests
{
    private static GoogleIdTokenProvider CreateIdTokenProvider()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost/api/",
            })
            .Build();
        return new GoogleIdTokenProvider(config);
    }

    /**
     * ApplyBearer が IAP ヘッダを API リクエストへ付与する
     */
    [Fact]
    public async Task ApiClient_apply_bearer_forwards_iap_assertion()
    {
        var store = new IapAssertionStore();
        store.Set("forward-me-iap-jwt");

        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var client = new ApiClient(http, store, accessor, CreateIdTokenProvider(), new InquiryContext());

        // IAP アサーションを付与して GET
        client.ApplyBearer();
        await http.GetAsync("MCustomers");

        var request = Assert.Single(handler.Requests);
        Assert.True(request.Headers.TryGetValues(IapAssertionStore.HeaderName, out var values));
        Assert.Equal("forward-me-iap-jwt", Assert.Single(values));
        // ローカルではメタデータが無いので Google ID トークンは付かない
        Assert.Null(request.Headers.Authorization);
    }

    /**
     * アサーションが無いときは IAP ヘッダを付けない
     */
    [Fact]
    public async Task ApiClient_apply_bearer_without_assertion_skips_header()
    {
        var store = new IapAssertionStore();
        var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var client = new ApiClient(http, store, new HttpContextAccessor(), CreateIdTokenProvider(), new InquiryContext());

        client.ApplyBearer();
        await http.GetAsync("MCustomers");

        var request = Assert.Single(handler.Requests);
        Assert.False(request.Headers.Contains(IapAssertionStore.HeaderName));
    }
}
