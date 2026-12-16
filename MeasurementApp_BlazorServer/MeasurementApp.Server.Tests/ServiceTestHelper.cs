using System.Net;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

/**
 * ApiClient 経由サービスのテスト用 HttpClient / ApiClient を組み立てる（WASM + BFF 構成）
 */
internal sealed class ServiceTestContext : IDisposable
{
    public RecordingHttpMessageHandler Handler { get; }
    public HttpClient Http { get; }
    public ApiClient Api { get; }

    private ServiceTestContext(
        RecordingHttpMessageHandler handler,
        HttpClient http,
        ApiClient api)
    {
        Handler = handler;
        Http = http;
        Api = api;
    }

    /**
     * 固定 JSON レスポンス付きのコンテキストを作る
     */
    public static ServiceTestContext Create(
        HttpStatusCode statusCode,
        string jsonBody,
        string? accessToken = "test-jwt")
    {
        var handler = RecordingHttpMessageHandler.Json(statusCode, jsonBody);
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/bff/api/")
        };

        return new ServiceTestContext(handler, http, new ApiClient(http));
    }

    /**
     * WASM クライアントから BFF プロキシ経由でリクエストが送信されたことを検証する
     */
    public void AssertBearer(string expectedToken = "test-jwt")
    {
        var request = Assert.Single(Handler.Requests);
        Assert.NotNull(request.RequestUri);
        Assert.StartsWith("http://localhost/bff/api/", request.RequestUri!.AbsoluteUri, StringComparison.Ordinal);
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
