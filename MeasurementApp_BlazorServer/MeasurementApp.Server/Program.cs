using MeasurementApp;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Radzen;

var builder = WebApplication.CreateBuilder(args);

// OTLP 送信時は標準プロバイダを外し、OTel Logging に寄せる
var otlpEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
    ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];
if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Logging.ClearProviders();
}

// OpenTelemetry: トレース / メトリクス / ログを収集。OTLP 先があるときだけ Collector へ送出
builder.AddMeasurementOpenTelemetry("measurement-app");


builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor()
    .AddCircuitOptions(o => o.DetailedErrors = true);

builder.Services.AddRadzenComponents();
builder.Services.AddHttpContextAccessor();

// ---- Base URL (from appsettings.json)
var baseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
    throw new InvalidOperationException("Api:BaseUrl is missing. Set it in appsettings.json");

// Services in the existing MAUI code build absolute URLs using string.Format(Constants.RestUrl, ...).
// Keep that behavior, but set the base at startup from appsettings.
PdfProxyController.RestUrl = $"{baseUrl.TrimEnd('/')}/{{0}}";

// ---- Auth: IAP assertion（パスワード / API JWT は使わない）
// IMPORTANT: Scoped to avoid token leakage across Blazor Server users.
builder.Services.AddScoped<IapAssertionStore>();
builder.Services.AddSingleton<GoogleIdTokenProvider>();
builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<CircuitHandler, IapCircuitHandler>();

// ---- HttpClient (calls existing WebAPI)
builder.Services.AddHttpClient("Api", client =>
{
    client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
});

builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return factory.CreateClient("Api");
});

// ---- App services
builder.Services.AddScoped<HeaderService>();
builder.Services.AddScoped<FooterService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<AuthTokenStore>();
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

app.UsePathBase("/MeasurementSystem");

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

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
