using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using MeasurementSystemAPI.Controllers;
using MeasurementSystemAPI.Services;

namespace MeasurementSystemAPI.Tests;

/**
 * 単体テストで使用する外部情報の設定保持
 */
public sealed class ApiTestFactory : WebApplicationFactory<UsersController>
{
    private readonly string _connectionString;
    public ApiTestFactory(string connectionString)
    {
        _connectionString = connectionString;
        // Program.cs reads AppSettings before the WebApplicationFactory host hooks are applied.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", connectionString);
        Environment.SetEnvironmentVariable("AppSettings__Secret", TestJwt.Secret);
        Environment.SetEnvironmentVariable("Hosting__Https", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICloudObjectStorage>();
            services.AddSingleton<ICloudObjectStorage, InMemoryCloudObjectStorage>();
        });
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,    // DB
                ["AppSettings:Secret"]                  = TestJwt.Secret,       // JWTトークン
                ["Hosting:Https"]                       = "false",              // HTTPS通信
                ["ImageSettings:Directory"]              = Path.Combine(
                    Path.GetTempPath(), "measurement-system-api-tests", "images"),
                ["ImageSettings:URL"]                    = "https://example.test/MeasurementSystemImages",
                ["PdfSettings:Directory"]                = Path.Combine(
                    Path.GetTempPath(), "measurement-system-api-tests", "pdfs"),
                ["PdfSettings:URL"]                     = "https://example.test/MeasurementSystemPdfs",
                ["PdfSettings:PdfMaxMB"]                 = "10",
                ["Storage:PdfBucket"]                    = "test-pdf",
                ["Storage:ImageBucket"]                  = "test-image"
            }));
    }
}
