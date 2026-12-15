using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MeasurementApp.Observability;

/**
 * OpenTelemetry（OTel）の DI 登録。
 * Blazor Server 側でもトレースとメトリクスを収集し、
 * OTLP エンドポイントが設定されているときだけ Collector / Cloud 側へ送る。
 * （API と違い EF Core 計装は無い。DB は API 経由のため）
 */
public static class OpenTelemetrySetup
{
    /**
     * WebApplicationBuilder に OTel を追加する。
     * defaultServiceName は環境変数・設定が無いときのサービス識別名（例: measurement-app）。
     */
    public static WebApplicationBuilder AddMeasurementOpenTelemetry(this WebApplicationBuilder builder, string defaultServiceName)
    {
        // テレメトリに載せるサービス名（Cloud Trace 上で Blazor と API を区別するため）
        // 優先順位: 環境変数 OTEL_SERVICE_NAME → appsettings OpenTelemetry:ServiceName → 引数の既定値
        var serviceName = Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME")
            ?? builder.Configuration["OpenTelemetry:ServiceName"]
            ?? defaultServiceName;

        // OTLP の送信先（例: http://otel-collector:4317）
        // 未設定なら計装は有効でも Exporter を付けず、外部へは送らない（ローカルでも落ちない）
        var endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
            ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];
        var exportOtlp = !string.IsNullOrWhiteSpace(endpoint);

        builder.Services.AddOpenTelemetry()
            // Resource = 「誰のテレメトリか」を表す属性（service.name / version / namespace）
            .ConfigureResource(resource => resource
                .AddService(serviceName: serviceName, serviceVersion: typeof(OpenTelemetrySetup).Assembly.GetName().Version?.ToString() ?? "1.0.0")
                .AddAttributes(new KeyValuePair<string, object>[]
                {
                    new("service.namespace", "measurement"),
                }))
            // ----- Traces: リクエスト単位のスパン（呼び出しの流れ） -----
            .WithTracing(tracing =>
            {
                tracing
                    // 受信 HTTP（ASP.NET Core / Blazor Hub 含む）を自動計装。/health と静的は除外
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.RecordException = true;
                        options.Filter = context =>
                            !context.Request.Path.StartsWithSegments("/health")
                            && !context.Request.Path.StartsWithSegments("/_blazor")
                            && !context.Request.Path.StartsWithSegments("/_framework");
                    })
                    // 送信 HttpClient 呼び出しを自動計装（API への呼び出しなど）
                    // 問い合わせ番号（X-Inquiry-Id）をスパン属性 ms.inquiry_id に写し、Cloud Trace で検索できるようにする
                    .AddHttpClientInstrumentation(options =>
                    {
                        options.RecordException = true;
                        options.EnrichWithHttpRequestMessage = (activity, request) =>
                        {
                            if (request.Headers.TryGetValues(InquiryContext.HeaderName, out var values))
                            {
                                activity.SetTag(InquiryContext.AttributeName, values.FirstOrDefault());
                            }
                        };
                    });

                // エンドポイントがあるときだけ OTLP でトレースを送出
                if (exportOtlp)
                {
                    tracing.AddOtlpExporter();
                }
            })
            // ----- Metrics: カウンタ / ヒストグラム等の数値 -----
            .WithMetrics(metrics =>
            {
                metrics
                    // ASP.NET Core のリクエスト数・所要時間など
                    .AddAspNetCoreInstrumentation()
                    // HttpClient の送信側メトリクス（API 呼び出し）
                    .AddHttpClientInstrumentation()
                    // GC / スレッドプール / 例外などランタイム指標
                    .AddRuntimeInstrumentation();

                // エンドポイントがあるときだけ OTLP でメトリクスを送出
                if (exportOtlp)
                {
                    metrics.AddOtlpExporter();
                }
            })
            // ----- Logs: ILogger を OTLP 経由で Collector へ -----
            // IncludeScopes: InquiryCircuitHandler が張るスコープ（ms.inquiry_id）をログ属性に含める
            .WithLogging(logging =>
            {
                if (exportOtlp)
                {
                    logging.AddOtlpExporter();
                }
            }, options =>
            {
                options.IncludeScopes = true;
                options.IncludeFormattedMessage = true;
            });

        return builder;
    }
}
