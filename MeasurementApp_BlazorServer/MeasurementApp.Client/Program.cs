using MeasurementApp.Service;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Radzen;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddRadzenComponents();

// 同一オリジン（BFF / 静的アセット / /bff/auth/session 等）用 HttpClient
var hostBaseUri = new Uri(builder.HostEnvironment.BaseAddress);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = hostBaseUri });

// バックエンド API は BFF プロキシ（/bff/api/）経由で呼び出す
builder.Services.AddScoped(_ => new ApiClient(new HttpClient
{
    BaseAddress = new Uri(hostBaseUri, "bff/api/")
}));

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
builder.Services.AddScoped<MeasurementApp.Features.OfflineDraft.IOfflineDraftStorage, MeasurementApp.Features.OfflineDraft.BrowserOfflineDraftStorage>();
builder.Services.AddScoped<MeasurementApp.Features.OfflineDraft.OfflineDraftService>();
builder.Services.AddScoped<MeasurementApp.Features.Metrics.BusinessMetricsClient>();

await builder.Build().RunAsync();
