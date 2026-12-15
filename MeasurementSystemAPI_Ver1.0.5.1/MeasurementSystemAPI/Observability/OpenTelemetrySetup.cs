using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using MeasurementSystemAPI.Services;

namespace MeasurementSystemAPI.Observability;

/**
 * OpenTelemetry（OTel）の DI 登録。
 * トレース（分散追跡）とメトリクス（数値指標）を収集し、
 * OTLP エンドポイントが設定されているときだけ Collector / Cloud 側へ送る。
 */
public static class OpenTelemetrySetup
{
    /**
     * WebApplicationBuilder に OTel を追加する。
     * defaultServiceName は環境変数・設定が無いときのサービス識別名（例: measurement-api）。
     */
    public static WebApplicationBuilder AddMeasurementOpenTelemetry(this WebApplicationBuilder builder, string defaultServiceName)
    {
        // テレメトリに載せるサービス名（Cloud Trace 上でアプリを区別するため）
        // 優先順位: 環境変数 OTEL_SERVICE_NAME → appsettings OpenTelemetry:ServiceName → 引数の既定値
        var serviceName = Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME")
            ?? builder.Configuration["OpenTelemetry:ServiceName"]
            ?? defaultServiceName;

        // OTLP の送信先（例: http://otel-collector:4317）
        // 未設定なら計装は有効でも Exporter を付けず、外部へは送らない（ローカルでも落ちない）
        var endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
            ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];
        var exportOtlp = !string.IsNullOrWhiteSpace(endpoint);

        builder.Services.AddSingleton<ICloudObjectStorage, CloudObjectStorage>();

        // 問い合わせ番号（X-Inquiry-Id）をスパン・ログに載せ、応答に X-Trace-Id を返す
        builder.Services.AddInquiryTracing();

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
                    // 受信 HTTP（ASP.NET Core）を自動計装。/health はノイズになるので除外
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        // 未処理例外をスパンのイベントとして記録する（問い合わせ時に原因を辿るため）
                        options.RecordException = true;
                        options.Filter = context =>
                            !context.Request.Path.StartsWithSegments("/health");
                    })
                    // 送信 HttpClient 呼び出しを自動計装（下流 API への伝播）
                    .AddHttpClientInstrumentation(options => options.RecordException = true)
                    // EF Core の DB クエリをスパン化（API のみ。SQL の遅延調査用）
                    .AddEntityFrameworkCoreInstrumentation();

                // エンドポイントがあるときだけ OTLP でトレースを送出
                // （プロトコルは環境変数 OTEL_EXPORTER_OTLP_PROTOCOL 等で制御）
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
                    // HttpClient の送信側メトリクス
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
            // IncludeScopes: InquiryTracing が張るスコープ（ms.inquiry_id）をログ属性に含める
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
