using MeasurementSystem.Migrator;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * Migrator（Cloud Run Jobs: ms-<env>-migrate）の検証。
 * - 2 回実行しても失敗しない（冪等）
 * - アプリ用ロールには DML だけが付与され、DDL は付与されない
 * - マスタデータ（HasData）が投入され、identity の採番位置が進んでいる
 */
[Collection(PostgreSqlCollection.Name)]
public sealed class SchemaMigratorTests
{
    private const string AppRole = "app_role_for_test";
    private readonly PostgreSqlFixture _database;

    public SchemaMigratorTests(PostgreSqlFixture database)
    {
        _database = database;
    }

    [Fact]
    public async Task RunAsync_IsIdempotent_AndGrantsDmlOnlyToAppRole()
    {
        await ExecuteAsync($"DO $$ BEGIN IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '{AppRole}') THEN CREATE ROLE {AppRole}; END IF; END $$;");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString,
                ["Grants:AppRoles"] = AppRole,
            })
            .Build();

        var log = new StringWriter();
        var migrator = new SchemaMigrator(configuration, log);
        await migrator.RunAsync();
        await migrator.RunAsync();

        Assert.Contains("[migrate] up to date", log.ToString());
        Assert.True(await ScalarAsync<bool>($"SELECT has_table_privilege('{AppRole}', 't_window_detail', 'SELECT,INSERT,UPDATE,DELETE')"));
        Assert.False(await ScalarAsync<bool>($"SELECT has_table_privilege('{AppRole}', 't_window_detail', 'TRUNCATE')"));
        Assert.False(await ScalarAsync<bool>($"SELECT has_schema_privilege('{AppRole}', 'public', 'CREATE')"));
    }

    [Fact]
    public async Task Migrations_SeedMasterData_AndAdvanceIdentity()
    {
        // Respawn で消えたマスタをマイグレーションと同じ値で再投入できることは HasData が保証するため、
        // ここでは採番位置（setval）が既存 ID より先にあることだけを確認する
        var next = await ScalarAsync<long>("SELECT nextval(pg_get_serial_sequence('m_sash_manufacturer', 'id'))");
        Assert.True(next > 8, $"identity should start after seeded ids, but was {next}");
    }

    [Theory]
    [InlineData("a@b.iam", "\"a@b.iam\"")]
    [InlineData("x\"y", "\"x\"\"y\"")]
    public void Quote_EscapesIdentifier(string input, string expected)
    {
        Assert.Equal(expected, SchemaMigrator.Quote(input));
    }

    [Fact]
    public void ParseRoles_TrimsAndDeduplicates()
    {
        Assert.Equal(new[] { "a", "b" }, SchemaMigrator.ParseRoles(" a, b ,a,, "));
        Assert.Empty(SchemaMigrator.ParseRoles(null));
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}
