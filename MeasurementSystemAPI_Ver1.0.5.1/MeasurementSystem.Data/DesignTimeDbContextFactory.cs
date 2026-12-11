using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MeasurementSystemAPI;

/**
 * dotnet ef（migrations add / script）用のファクトリ。
 * API を起動せずに Data プロジェクト単体でマイグレーションを作れるようにする。
 * 接続先は MIGRATIONS_CONNECTION_STRING（未設定ならローカル既定値。migrations add では接続しない）。
 */
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MIGRATIONS_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=measurement;Username=postgres";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
