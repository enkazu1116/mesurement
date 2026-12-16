using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * 統合テスト用に、テストクラス間でテストデータ・リソースの共有
 */
[CollectionDefinition("PostgreSQL integration", DisableParallelization = true)]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSQL integration";
}

/**
 * 統合テストでは、DBコンテナを用意し、そのテストDBを利用してDBを接続したテストを実施する。
 * そのため、Postgresのライフタイムを定義する
 * NuGetからRespawnをインストールした上でのテストとなる。
 */
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly string? _externalConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION_STRING");
    private readonly PostgreSqlContainer? _postgres;

    public PostgreSqlFixture()
    {
        if (string.IsNullOrWhiteSpace(_externalConnectionString))
        {
            var dumpPath = Path.Combine(AppContext.BaseDirectory, "mss_db_20261105.sql");
            if (!File.Exists(dumpPath))
            {
                dumpPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../mss_db_20261105.sql"));
            }

            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16")
                .WithDatabase("postgres")
                .WithUsername("postgres")
                .WithPassword("integration-test-only")
                .WithResourceMapping(new FileInfo(dumpPath), "/tmp")
                .Build();
        }
    }

    private Respawner _respawner = null!;
    public string ConnectionString => _externalConnectionString ?? _postgres!.GetConnectionString();

    // DBの初期化
    public async Task InitializeAsync()
    {
        if (_postgres is not null)
        {
            await _postgres.StartAsync();
            var restore = await _postgres.ExecAsync(new[]
            {
                "pg_restore", "--schema-only", "--no-owner", "--no-privileges",
                "-U", "postgres", "-d", "postgres", "/tmp/mss_db_20261105.sql"
            });
            if (restore.ExitCode != 0)
                throw new InvalidOperationException($"Could not restore PostgreSQL test schema: {restore.Stderr}");
        }

        // コネクションの確立
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = new[] { "public" }
        });

        await ResetAsync();
    }

    // DBのリセット
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    public Task DisposeAsync() => _postgres?.DisposeAsync().AsTask() ?? Task.CompletedTask;
}
