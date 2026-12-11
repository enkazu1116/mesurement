using System.Security.Cryptography;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP 固定鍵 + InMemory DB を差し込んだ WebApplicationFactory（E2E 用）
 */
public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly ECDsa _privateKey;
    private readonly ECDsaSecurityKey _publicKey;
    private readonly string _kid;
    private readonly string _dbName = "e2e-" + Guid.NewGuid().ToString("N");

    public ECDsa PrivateKey => _privateKey;
    public string Kid => _kid;

    public const string AdminLoginId = "adminuser";
    public const string AdminEmail = "adminuser@example.com";
    public const int AdminUserId = 1;
    public const int ManagerRoleId = 2;

    public ApiWebApplicationFactory()
    {
        (_privateKey, _publicKey, _kid) = IapTestJwtFactory.CreateEs256Key();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["IapJwt:Audience"] = IapTestJwtFactory.Audience,
                ["IapJwt:Issuer"] = IapTestJwtFactory.Issuer,
                ["IapJwt:ClockSkewSeconds"] = "60",
                ["Hosting:Https"] = "false",
                ["AppSettings:Secret"] = "test-secret-key-at-least-32-chars!!",
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=127.0.0.1;Port=5432;Database=mss_test;Username=postgres;Password=test",
            });
        });

        builder.ConfigureServices(services =>
        {
            services.AddSingleton(new StaticIapSigningKeySource(new[] { _publicKey }));
        });

        builder.ConfigureTestServices(services =>
        {
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                            || (d.ServiceType.IsGenericType
                                && d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)
                                && d.ServiceType.GenericTypeArguments[0] == typeof(ApplicationDbContext)))
                .ToList();
            foreach (var d in toRemove)
            {
                services.Remove(d);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public void SeedAdminAndCustomer()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.EnsureCreated();

        // EnsureCreated でマスタ（HasData: 1=ROLE_WORKER, 2=ROLE_MANAGER）が入る。無い場合だけ補う
        if (!db.MRoles.Any(r => r.Id == ManagerRoleId))
        {
            db.MRoles.Add(new MRole
            {
                Id = ManagerRoleId,
                Name = "ROLE_MANAGER",
                DeleteFlag = false,
                InsertUser = "e2e",
                InsertDateTime = DateTime.UtcNow,
                UpdateUser = "e2e",
                UpdateDateTime = DateTime.UtcNow,
            });
        }

        if (!db.MUsers.Any(u => u.Id == AdminUserId))
        {
            db.MUsers.Add(new MUser
            {
                Id = AdminUserId,
                LoginId = AdminLoginId,
                Name = "E2E Admin",
                Password = "unused",
                RoleId = ManagerRoleId,
                DeleteFlag = false,
                InsertUser = "e2e",
                InsertDateTime = DateTime.UtcNow,
                UpdateUser = "e2e",
                UpdateDateTime = DateTime.UtcNow,
            });
        }

        if (!db.MCustomers.Any())
        {
            db.MCustomers.Add(new MCustomer
            {
                Id = 100,
                Code = "C-E2E",
                Name = "E2E顧客",
                DeleteFlag = false,
                InsertUser = "e2e",
                InsertDateTime = DateTime.UtcNow,
                UpdateUser = "e2e",
                UpdateDateTime = DateTime.UtcNow,
            });
        }

        db.SaveChanges();
    }

    public string CreateValidIapJwt(
        string email = AdminEmail,
        string loginHint = AdminLoginId,
        string provider = "password")
    {
        return IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            new
            {
                sub = loginHint,
                email,
                email_verified = true,
                name = "E2E User",
                firebase = new { sign_in_provider = provider }
            },
            topLevelEmail: email,
            topLevelSub: loginHint);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _privateKey.Dispose();
        }

        base.Dispose(disposing);
    }
}
