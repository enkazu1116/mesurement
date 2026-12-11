using Microsoft.Extensions.Configuration;

namespace MeasurementSystem.Migrator;

/**
 * Cloud Run Jobs のエントリポイント。失敗時は非 0 で終了し、パイプラインのデプロイを止める。
 * （トップレベルステートメントにすると、テストから見える Program 型が API の Program と衝突するため明示クラスにしている）
 */
internal static class MigratorEntryPoint
{
    public static async Task<int> Main()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(15));

        try
        {
            await new SchemaMigrator(configuration, Console.Out).RunAsync(cts.Token);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[migrator] failed: {ex}");
            return 1;
        }
    }
}
