using System.Diagnostics;
using System.Text.RegularExpressions;

namespace MeasurementSystemAPI.Observability;

/**
 * 問い合わせ対応のためのトレース属性付け。
 *
 * - Blazor が付ける X-Inquiry-Id（画面に表示している問い合わせ番号）を、
 *   リクエストのスパン属性 ms.inquiry_id とログスコープに載せる。
 * - 応答ヘッダー X-Trace-Id にトレース ID を返す（Blazor 側のログや手動調査から辿れるように）。
 * - 利用者の内部 ID（enduser.id）は認証成功時に IapAuthenticationHandler が付ける。
 *
 * Program.cs（Shift-JIS）を触らずにパイプラインの先頭へ差し込むため IStartupFilter で登録する。
 */
public static partial class InquiryTracing
{
    public const string HeaderName = "X-Inquiry-Id";
    public const string AttributeName = "ms.inquiry_id";
    public const string TraceIdHeaderName = "X-Trace-Id";

    // 画面側の形式（例: K7P2-QX9M）に限定し、任意文字列がログに入らないようにする
    [GeneratedRegex("^[A-Z0-9-]{4,16}$")]
    private static partial Regex InquiryIdPattern();

    public static IServiceCollection AddInquiryTracing(this IServiceCollection services)
    {
        services.AddTransient<IStartupFilter, InquiryTracingStartupFilter>();
        return services;
    }

    /** ヘッダーの値が問い合わせ番号の形式なら返す。それ以外は null */
    public static string? ReadInquiryId(HttpRequest request)
    {
        var value = request.Headers[HeaderName].ToString();
        return InquiryIdPattern().IsMatch(value) ? value : null;
    }

    private sealed class InquiryTracingStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseMiddleware<InquiryTracingMiddleware>();
            next(app);
        };
    }

    // UseMiddleware<T> がリフレクションで生成・呼び出すため、private だと
    // 静的解析（S1144）に未使用と判定される。internal にしておく。
    internal sealed class InquiryTracingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<InquiryTracingMiddleware> _logger;

        public InquiryTracingMiddleware(RequestDelegate next, ILogger<InquiryTracingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var activity = Activity.Current;
            if (activity is not null)
            {
                var traceId = activity.TraceId.ToHexString();
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers[TraceIdHeaderName] = traceId;
                    return Task.CompletedTask;
                });
            }

            var inquiryId = ReadInquiryId(context.Request);
            if (inquiryId is null)
            {
                await _next(context);
                return;
            }

            activity?.SetTag(AttributeName, inquiryId);
            using (_logger.BeginScope(new Dictionary<string, object> { [AttributeName] = inquiryId }))
            {
                await _next(context);
            }
        }
    }
}
