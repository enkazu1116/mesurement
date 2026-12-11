using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Observability;
using MeasurementSystemAPI.Security.Iap.Authentication;
using MeasurementSystemAPI.Security.Iap.Jwt;
using MeasurementSystemAPI.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using NLog.Extensions.Logging;
using NLog.Web;

var builder = WebApplication.CreateBuilder(args);

// OTLP 送信時は標準プロバイダを外し、OTel Logging に寄せる
var otlpEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
    ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];
if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Logging.ClearProviders();
}

// OpenTelemetry: トレース / メトリクス / ログを収集。OTLP 先があるときだけ Collector へ送出
builder.AddMeasurementOpenTelemetry("measurement-api");


// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Cloud Run では IAM DB 認証（Database:UseIamAuth）、ローカル / テストは接続文字列
// （DI 解決時に組み立てる。WebApplicationFactory が差し込む設定も反映される）
builder.Services.AddSingleton(sp => DatabaseConnection.BuildDataSource(sp.GetRequiredService<IConfiguration>()));
builder.Services.AddDbContext<ApplicationDbContext>(
    (sp, options) => DatabaseConnection.Configure(options, sp.GetRequiredService<IConfiguration>(), sp)
    );

// CORSポリシーを追加
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

// AppSettings は互換のため残す（業務認証は IAP）
var appSettingsSection = builder.Configuration.GetSection("AppSettings");
builder.Services.Configure<AppSettings>(appSettingsSection);

// IAP JWT（x-goog-iap-jwt-assertion）を唯一の認証方式にする
builder.Services.AddIapJwtAuthentication(builder.Configuration);
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddSwaggerGen(static options =>
{
    var securitySchema = new OpenApiSecurityScheme
    {
        Description = "IAP JWT via x-goog-iap-jwt-assertion header.",
        Name = IapJwtValidator.AssertionHeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "IapJwt"
        }
    };

    options.AddSecurityDefinition("IapJwt", securitySchema);

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securitySchema, Array.Empty<string>() }
    });
});

// builderにNLogを追加する
builder.Logging.AddNLog();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// プロキシヘッダを有効にする
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (app.Configuration.GetValue("Hosting:Https", true))
{
    app.UseHttpsRedirection();
}

// CORSポリシーを適用
app.UseCors("AllowAllOrigins");

app.UseAuthentication(); // 認証ミドルウェア
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", async (ApplicationDbContext db) =>
{
    try
    {
        return await db.Database.CanConnectAsync()
            ? Results.Ok(new { status = "ok" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

/**
 * WebApplicationFactory 用のエントリ公開
 */
public partial class Program
{
}
