using MeasurementSystemAPI.Controllers;
using MeasurementSystemAPI.Security.Iap;
using MeasurementSystemAPI.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MeasurementSystemAPI.Tests;

/**
 * 統合テスト用 WebApplicationFactory（PostgreSQL + IAP 固定鍵）
 */
public sealed class ApiTestFactory : WebApplicationFactory<UsersController>
{
    private readonly string _connectionString;

    public ApiTestFactory(string connectionString)
    {
        _connectionString = connectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", connectionString);
        Environment.SetEnvironmentVariable("Hosting__Https", "false");
        Environment.SetEnvironmentVariable("IapJwt__Audience", IapTestJwtFactory.Audience);
        Environment.SetEnvironmentVariable("IapJwt__Issuer", IapTestJwtFactory.Issuer);
        Environment.SetEnvironmentVariable("AppSettings__Secret", "unused-after-iap-migration-but-required");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.AddSingleton(new StaticIapSigningKeySource(new[] { TestJwt.PublicKey }));
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICloudObjectStorage>();
            services.AddSingleton<ICloudObjectStorage, InMemoryCloudObjectStorage>();
        });

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["AppSettings:Secret"] = "unused-after-iap-migration-but-required",
                ["Hosting:Https"] = "false",
                ["IapJwt:Audience"] = IapTestJwtFactory.Audience,
                ["IapJwt:Issuer"] = IapTestJwtFactory.Issuer,
                ["IapJwt:ClockSkewSeconds"] = "60",
                ["ImageSettings:Directory"] = Path.Combine(
                    Path.GetTempPath(), "measurement-system-api-tests", "images"),
                ["ImageSettings:URL"] = "https://example.test/MeasurementSystemImages",
                ["PdfSettings:Directory"] = Path.Combine(
                    Path.GetTempPath(), "measurement-system-api-tests", "pdfs"),
                ["PdfSettings:URL"] = "https://example.test/MeasurementSystemPdfs",
                ["PdfSettings:PdfMaxMB"] = "10",
                ["Storage:PdfBucket"] = "test-pdf",
                ["Storage:ImageBucket"] = "test-image"
            }));
    }

    /**
     * IAP 認証済みクライアントを返す（必要ユーザーを自動投入）
     */
    public HttpClient CreateAuthenticatedClient(string? jwt = null)
    {
        TestAuthUsers.Ensure(this);
        var client = CreateClient();
        TestAuthUsers.ApplyIap(client, jwt);
        return client;
    }
}
