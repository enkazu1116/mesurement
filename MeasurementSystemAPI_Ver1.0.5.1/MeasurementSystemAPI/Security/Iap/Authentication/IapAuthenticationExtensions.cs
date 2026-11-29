using MeasurementSystemAPI.Security.Iap.Jwt;
using MeasurementSystemAPI.Security.Iap.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Security.Iap.Authentication;

/**
 * IAP 認証の DI 登録
 */
public static class IapAuthenticationExtensions
{
    public static AuthenticationBuilder AddIapJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<IapJwtOptions>(configuration.GetSection(IapJwtOptions.SectionName));

        // 公開鍵: 明示的な静的鍵が無ければ Google JWK を取得
        services.AddSingleton<IIapSigningKeySource>(sp =>
        {
            var existing = sp.GetService<StaticIapSigningKeySource>();
            if (existing is not null)
            {
                return existing;
            }

            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            return new HttpIapSigningKeySource(http);
        });

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<IapJwtOptions>>().Value;
            var keySource = sp.GetRequiredService<IIapSigningKeySource>();
            return new IapJwtValidator(options, keySource);
        });

        services.AddScoped<IAppUserDirectory, EfAppUserDirectory>();
        services.AddScoped<AppUserAuthenticator>();

        return services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = IapAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = IapAuthenticationHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, IapAuthenticationHandler>(
                IapAuthenticationHandler.SchemeName,
                _ => { });
    }

    /**
     * テスト用: 固定検証鍵を先に登録する
     */
    public static IServiceCollection AddStaticIapSigningKeys(
        this IServiceCollection services,
        IEnumerable<SecurityKey> keys)
    {
        services.AddSingleton(new StaticIapSigningKeySource(keys));
        return services;
    }
}
