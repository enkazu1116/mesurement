using System.Net;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace MeasurementApp.Server.Tests;

/**
 * ApiClient 経由サービスのテスト用 HttpClient / IapAssertionStore を組み立てる
 */
internal sealed class ServiceTestContext : IDisposable
{
    public RecordingHttpMessageHandler Handler { get; }
    public HttpClient Http { get; }
    public IapAssertionStore Assertions { get; }
    public ApiClient Api { get; }

    private ServiceTestContext(
        RecordingHttpMessageHandler handler,
        HttpClient http,
        IapAssertionStore assertions,
        ApiClient api)
    {
        Handler = handler;
        Http = http;
        Assertions = assertions;
        Api = api;
    }

    /**
     * 固定 JSON レスポンスと IAP アサーション付きのコンテキストを作る
     */
    public static ServiceTestContext Create(
        HttpStatusCode statusCode,
        string jsonBody,
        string? accessToken = "test-iap-jwt")
    {
        var handler = RecordingHttpMessageHandler.Json(statusCode, jsonBody);
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/api/")
        };
        var assertions = new IapAssertionStore();
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            assertions.Set(accessToken);
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://localhost/api/",
            })
            .Build();

        var api = new ApiClient(
            http,
            assertions,
            new HttpContextAccessor(),
            new GoogleIdTokenProvider(config),
            new InquiryContext());

        return new ServiceTestContext(handler, http, assertions, api);
    }

    /**
     * 送信リクエストに IAP アサーションヘッダが付いていることを検証する
     */
    public void AssertBearer(string expectedToken = "test-iap-jwt")
    {
        var request = Assert.Single(Handler.Requests);
        Assert.True(
            request.Headers.TryGetValues(IapAssertionStore.HeaderName, out var values),
            $"Expected header '{IapAssertionStore.HeaderName}' to be present.");
        Assert.Equal(expectedToken, Assert.Single(values));
    }

    public void Dispose() => Http.Dispose();
}

/**
 * サービス層テスト向けの最小 JSON fixture
 */
internal static class ServiceFixtures
{
    public const string CustomerListJson =
        """[{"id":1,"code":"C001","name":"顧客A","updateDateTime":"2024-01-01"}]""";

    public const string SiteListJson =
        """[{"id":10,"code":"S001","name":"現場A","complete":false,"updateDateTime":"2024-01-01"}]""";

    public const string BuildingListJson =
        """[{"id":20,"buildingNumber":1,"buildingName":"1棟","updateDateTime":"2024-01-01"}]""";

    public const string FloorListJson =
        """[{"id":30,"floorNumber":1,"updateDateTime":"2024-01-01","rooms":[],"hasPdf":false}]""";

    public const string RoomJson =
        """{"id":40,"roomNumber":101,"completeNum":0,"windowNum":0,"updateDateTime":"2024-01-01"}""";

    public const string FloorPlanJson =
        """{"id":50,"roomId":40,"wallNumber":4,"entrancePositionNumber":1,"name":"間取り","deleteFlag":false,"insertUser":"u","insertDateTime":"","updateUser":"u","updateDateTime":"","windows":[],"disabledCells":[]}""";

    public const string FloorPlanListJson =
        """[{"id":50,"roomId":0,"wallNumber":4,"entrancePositionNumber":1,"name":"テンプレ","deleteFlag":false,"insertUser":"u","insertDateTime":"","updateUser":"u","updateDateTime":"","windows":[],"disabledCells":[]}]""";

    public const string WindowNumberJson =
        """{"id":60,"floorPlanId":50,"windowNumber":1,"wallNumber":1,"positionNumber":1,"lineType":1,"lineNumber":1,"cellRow":1,"cellCol":1,"edgeType":1,"positionIndex":1,"completeFlag":false,"deleteFlag":false}""";

    public const string WindowDetailJson =
        """{"id":70,"windowNumberId":60,"windowNumber":1,"updateUser":"u","updateDateTime":"2024-01-01T00:00:00"}""";

    public const string EmptyObjectJson = "{}";
    public const string ErrorJson = """{"message":"error"}""";
}
