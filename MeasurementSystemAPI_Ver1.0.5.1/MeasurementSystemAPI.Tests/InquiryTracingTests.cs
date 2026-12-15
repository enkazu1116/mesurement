using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Json;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Observability;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * 問い合わせ番号（X-Inquiry-Id）がリクエストのスパンに載り、応答に X-Trace-Id が返ることを確認する。
 */
[Collection(PostgreSqlCollection.Name)]
public sealed class InquiryTracingTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly ApiTestFactory _factory;

    public InquiryTracingTests(PostgreSqlFixture database)
    {
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    [Fact]
    public async Task Inquiry_id_is_tagged_on_request_span_and_trace_id_is_returned()
    {
        var inquiryId = $"T{Guid.NewGuid():N}"[..9].ToUpperInvariant();
        var tagged = new ConcurrentBag<Activity>();

        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (Equals(activity.GetTagItem(InquiryTracing.AttributeName), inquiryId))
                {
                    tagged.Add(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Users/authenticate")
        {
            Content = JsonContent.Create(new LoginViewModel { UserName = "x", Password = "y" }),
        };
        request.Headers.Add(InquiryTracing.HeaderName, inquiryId);

        using var response = await client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues(InquiryTracing.TraceIdHeaderName, out var traceIds));
        var traceId = Assert.Single(traceIds);
        Assert.Matches("^[0-9a-f]{32}$", traceId);

        var span = Assert.Single(tagged);
        Assert.Equal(traceId, span.TraceId.ToHexString());
    }

    [Theory]
    [InlineData("K7P2-QX9M", "K7P2-QX9M")]
    [InlineData("ABCD", "ABCD")]
    [InlineData("", null)]
    [InlineData("abc-defg", null)]          // 小文字は画面側の形式ではない
    [InlineData("K7P2 QX9M", null)]         // 空白
    [InlineData("<script>alert(1)</script>", null)]
    [InlineData("ABCDEFGHIJKLMNOPQ", null)] // 17 文字
    public void ReadInquiryId_accepts_only_screen_format(string header, string? expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[InquiryTracing.HeaderName] = header;

        Assert.Equal(expected, InquiryTracing.ReadInquiryId(context.Request));
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
