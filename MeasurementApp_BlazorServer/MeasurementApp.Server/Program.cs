using MeasurementApp;
using MeasurementApp.Observability;
using MeasurementApp.Service;
using Microsoft.VisualBasic;
using Radzen;

var builder = WebApplication.CreateBuilder(args);

builder.AddMeasurementOpenTelemetry("measurement-app");

builder.Services.AddRazorPages();
//builder.Services.AddServerSideBlazor();
builder.Services.AddServerSideBlazor()
    .AddCircuitOptions(o => o.DetailedErrors = true);

builder.Services.AddRadzenComponents();

// ---- Base URL (from appsettings.json)
var baseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(baseUrl))
    throw new InvalidOperationException("Api:BaseUrl is missing. Set it in appsettings.json");

// Services in the existing MAUI code build absolute URLs using string.Format(Constants.RestUrl, ...).
// Keep that behavior, but set the base at startup from appsettings.
PdfProxyController.RestUrl = $"{baseUrl.TrimEnd('/')}/{{0}}";

// ---- Token store / Bearer handler (from MAUI source)
// IMPORTANT: Scoped to avoid token leakage across Blazor Server users.
builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<ApiClient>();

// ---- HttpClient (calls existing WebAPI)
// Named client used for all API calls.
builder.Services.AddHttpClient("Api", client =>
{
    client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
});

// Make the default HttpClient injection resolve to the named "Api" client,
// so existing services that take HttpClient keep working.
builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return factory.CreateClient("Api");
});

// ---- App services (from MAUI source)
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
