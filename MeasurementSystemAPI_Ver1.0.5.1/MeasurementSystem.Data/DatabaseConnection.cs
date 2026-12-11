using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MeasurementSystemAPI;

/**
 * DB 接続の組み立てを API / Migrator で共通化する。
 *
 * - Database:UseIamAuth=true（Cloud Run）:
 *     Cloud SQL の Private IP へ直接接続し、実行 SA の OAuth アクセストークンをパスワードとして渡す
 *     （Cloud SQL IAM データベース認証）。パスワードは保存しない。トークンは定期的に更新する。
 * - それ以外（ローカル / テスト）:
 *     ConnectionStrings:DefaultConnection をそのまま使う。
 */
public static class DatabaseConnection
{
    private const string SqlLoginScope = "https://www.googleapis.com/auth/sqlservice.login";

    public static bool UsesIamAuth(IConfiguration configuration) =>
        configuration.GetSection("Database").GetValue("UseIamAuth", false);

    /**
     * DbContext の接続設定。
     * IAM 認証時はトークン更新付きの NpgsqlDataSource（DI のシングルトン）を使う。
     * それ以外は接続文字列をそのまま渡す（ホストを何度も作るテストで EF の内部プロバイダが増え続けないように）。
     */
    public static void Configure(DbContextOptionsBuilder options, IConfiguration configuration, IServiceProvider services)
    {
        if (UsesIamAuth(configuration))
        {
            options.UseNpgsql(services.GetRequiredService<NpgsqlDataSource>());
        }
        else
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing."));
        }
    }

    public static NpgsqlDataSource BuildDataSource(IConfiguration configuration, string? userOverride = null)
    {
        var section = configuration.GetSection("Database");
        if (!section.GetValue("UseIamAuth", false))
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");
            return NpgsqlDataSource.Create(connectionString);
        }

        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = Required(section, "Host"),
            Port = section.GetValue("Port", 5432),
            Database = Required(section, "Name"),
            Username = userOverride ?? Required(section, "User"),
            // IAM 認証は TLS 必須。VPC 内の Private IP なので証明書の検証はしない（Require = 暗号化のみ）
            SslMode = SslMode.Require,
            MaxPoolSize = section.GetValue("MaxPoolSize", 20),
        };

        var builder = new NpgsqlDataSourceBuilder(csb.ConnectionString);
        var credential = GoogleCredential.GetApplicationDefault().CreateScoped(SqlLoginScope);

        // アクセストークンの有効期限（1 時間）より十分短い間隔で更新する
        builder.UsePeriodicPasswordProvider(
            async (_, ct) => await credential.UnderlyingCredential.GetAccessTokenForRequestAsync(cancellationToken: ct),
            successRefreshInterval: TimeSpan.FromMinutes(30),
            failureRefreshInterval: TimeSpan.FromSeconds(10));

        return builder.Build();
    }

    private static string Required(IConfigurationSection section, string key) =>
        section[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Database:{key} is missing.");
}
