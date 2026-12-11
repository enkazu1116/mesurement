using MeasurementSystemAPI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MeasurementSystem.Migrator;

/**
 * スキーマ移行の本体。Program から呼ぶほか、統合テストからも直接呼べるようにしている。
 *
 * 設定キー:
 *   Database:*                  … DatabaseConnection を参照（Cloud Run では UseIamAuth=true, User=Migrator の IAM ロール）
 *   ConnectionStrings:DefaultConnection … ローカル / テスト用
 *   Bootstrap:AdminUser / Bootstrap:AdminPassword
 *                               … 指定時のみ、admin で Migrator ロールに public スキーマの USAGE/CREATE を付与する
 *   Grants:AppRoles             … DML 権限を付与するアプリ用ロール（カンマ区切り）
 */
internal sealed class SchemaMigrator
{
    private readonly IConfiguration _configuration;
    private readonly TextWriter _log;

    public SchemaMigrator(IConfiguration configuration, TextWriter log)
    {
        _configuration = configuration;
        _log = log;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await BootstrapAsync(cancellationToken);

        await using var dataSource = DatabaseConnection.BuildDataSource(_configuration);
        await MigrateAsync(dataSource, cancellationToken);
        await GrantAppRolesAsync(dataSource, cancellationToken);
    }

    /**
     * Cloud SQL の IAM ユーザーは作成直後に何の権限も持たない。
     * public スキーマの所有者（cloudsqlsuperuser）に属する admin で、Migrator ロールに DDL 権限を与える。
     */
    private async Task BootstrapAsync(CancellationToken cancellationToken)
    {
        var adminPassword = _configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrEmpty(adminPassword))
        {
            _log.WriteLine("[bootstrap] skipped (Bootstrap:AdminPassword not set)");
            return;
        }

        var database = _configuration.GetSection("Database");
        var migratorRole = database["User"]
            ?? throw new InvalidOperationException("Database:User is required for bootstrap.");

        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = database["Host"],
            Port = database.GetValue("Port", 5432),
            Database = database["Name"],
            Username = _configuration["Bootstrap:AdminUser"] ?? "admin",
            Password = adminPassword,
            SslMode = SslMode.Require,
        };

        await using var connection = new NpgsqlConnection(csb.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, $"GRANT USAGE, CREATE ON SCHEMA public TO {Quote(migratorRole)};", cancellationToken);
        _log.WriteLine($"[bootstrap] granted schema privileges to {migratorRole}");
    }

    private async Task MigrateAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(dataSource)
            .Options;

        await using var db = new ApplicationDbContext(options);
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        _log.WriteLine(pending.Count == 0
            ? "[migrate] up to date"
            : $"[migrate] applying: {string.Join(", ", pending)}");

        await db.Database.MigrateAsync(cancellationToken);
        _log.WriteLine("[migrate] done");
    }

    /**
     * アプリ用ロールに DML のみを付与する（DDL は Migrator ロールだけが持つ）。
     * ALTER DEFAULT PRIVILEGES で、今後 Migrator が作るテーブル / シーケンスにも自動で付与される。
     */
    private async Task GrantAppRolesAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var roles = ParseRoles(_configuration["Grants:AppRoles"]);
        if (roles.Count == 0)
        {
            _log.WriteLine("[grants] skipped (Grants:AppRoles not set)");
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        foreach (var role in roles)
        {
            foreach (var sql in BuildGrantStatements(role))
            {
                await ExecuteAsync(connection, sql, cancellationToken);
            }

            _log.WriteLine($"[grants] granted DML to {role}");
        }
    }

    internal static IReadOnlyList<string> ParseRoles(string? value) =>
        (value ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    internal static IEnumerable<string> BuildGrantStatements(string role)
    {
        var r = Quote(role);
        yield return $"GRANT USAGE ON SCHEMA public TO {r};";
        yield return $"GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO {r};";
        yield return $"GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO {r};";
        yield return $"ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {r};";
        yield return $"ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO {r};";
    }

    /** ロール名は SA のメール形式（@ や . を含む）なので必ず識別子として引用する */
    internal static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
