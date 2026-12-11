using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Respawn.Graph;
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
 * スキーマは本番と同じ EF Core Migrations（MeasurementSystem.Data/Migrations）で作成するため、
 * マイグレーション自体もここで毎回検証される。
 * テストごとのデータ初期化は Respawn で行う（マイグレーション履歴テーブルは残す）。
 */
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly string? _externalConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION_STRING");
    private readonly PostgreSqlContainer? _postgres;

    public PostgreSqlFixture()
    {
        if (string.IsNullOrWhiteSpace(_externalConnectionString))
        {
            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16")
                .WithDatabase("postgres")
                .WithUsername("postgres")
                .WithPassword("integration-test-only")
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
        }

        // 本番と同じマイグレーションでスキーマを作る
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        await using (var db = new ApplicationDbContext(options))
        {
            await db.Database.MigrateAsync();
        }

        // コネクションの確立
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = new[] { "public" },
            TablesToIgnore = new Table[] { "__EFMigrationsHistory" }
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
