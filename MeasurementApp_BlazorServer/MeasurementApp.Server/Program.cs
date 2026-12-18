using MeasurementApp;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

/*
 * リバースプロキシ配下でクライアント情報を正しく扱うための設定
 * 設定しない場合、コンテナ内への通信がHTTPになってしまい、IAP認証機能が正常に動作しない
 * XForwardedFor: クライアントのIP Address
 * XForwardedProto: クライアントの通信プロトコル
 * KnownNetworks/KnownProxies: リバースプロキシのIP Addressを設定
 */
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// WebAPI/Blazor共通でオブザーバビリティを管理するためにOpenTelemetryを設定
// 標準ログを外さないと、OTel Loggingと二重になってしまうため、標準ログを外す
var otlpEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
    ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];
if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Logging.ClearProviders();
}
// OTel Collectorへ送信
builder.AddMeasurementOpenTelemetry("measurement-app");

// Pure Interactive WebAssembly + BFF ホスト構成
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddHttpContextAccessor();

// 基底URLを設定
var baseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
    throw new InvalidOperationException("Api:BaseUrl is missing. Set it in appsettings.json");

// BFF 側のバックエンド WebAPI 呼び出し用クライアントおよび GCP ID トークンプロバイダ
builder.Services.AddSingleton<GoogleIdTokenProvider>();
builder.Services.AddSingleton<BusinessMetricsRecorder>();
builder.Services.AddHttpClient("Api", client =>
{
    client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
});

builder.Services.AddControllers();

var app = builder.Build();

app.UseForwardedHeaders();

// アプリがどのURL配下で公開されるかを設定
var pathBase = app.Configuration["Hosting:PathBase"];
if (!string.IsNullOrWhiteSpace(pathBase) && pathBase != "/")
{
    // 基底URLの使用を明示し、アプリ内での相対URLの扱いを容易にする
    app.UsePathBase(pathBase);
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

// HTTPSの使用を強制する
if (app.Configuration.GetValue("Hosting:Https", true))
{
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();
app.UseAntiforgery();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.MapRazorComponents<MeasurementApp.Components.App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MeasurementApp.Components.Routes).Assembly);

app.Run();
