using MeasurementApp;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.HttpOverrides;
using Radzen;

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

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor()
    .AddCircuitOptions(o => o.DetailedErrors = true);
builder.Services.AddRadzenComponents();
builder.Services.AddHttpContextAccessor();

// 基底URLを設定
var baseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
    throw new InvalidOperationException("Api:BaseUrl is missing. Set it in appsettings.json");

// API呼び出し先URLを設定し、PDFプロキシコントローラーで使用する
PdfProxyController.RestUrl = $"{baseUrl.TrimEnd('/')}/{{0}}";

// 問い合わせ番号（回路＝タブ単位）。画面に表示し、API 呼び出しのヘッダーとトレースに載せる
builder.Services.AddScoped<InquiryContext>();

// IAP認証サービスをBuilderに追加
builder.Services.AddScoped<IapAssertionStore>();
builder.Services.AddSingleton<GoogleIdTokenProvider>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<CircuitHandler, IapCircuitHandler>();
// 画面操作中のログに問い合わせ番号（ms.inquiry_id）のスコープを付ける
builder.Services.AddScoped<CircuitHandler, InquiryCircuitHandler>();

// HTTPクライアントを追加
builder.Services.AddHttpClient("Api", client =>
{
    // 基底URLを設定
    client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
});

// APIクライアントを追加
// HTTPFactoryを使用して、APIクライアントを管理
builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return factory.CreateClient("Api");
});

// App services
builder.Services.AddScoped<HeaderService>();
builder.Services.AddScoped<FooterService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<UserSiteService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<SiteService>();
builder.Services.AddScoped<BuildingService>();
builder.Services.AddScoped<FloorService>();
builder.Services.AddScoped<FloorPdfService>();
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<FloorPlanService>();
builder.Services.AddScoped<FloorPlanTemplateService>();
builder.Services.AddScoped<WindowNumberService>();
builder.Services.AddScoped<WindowNumberTemplateService>();
builder.Services.AddScoped<WindowDetailService>();
builder.Services.AddScoped<WindowPhotoService>();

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

// HTTPSの使用を矯正する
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

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapBlazorHub();
app.MapControllers();
app.MapFallbackToPage("/_Host");

app.Run();
