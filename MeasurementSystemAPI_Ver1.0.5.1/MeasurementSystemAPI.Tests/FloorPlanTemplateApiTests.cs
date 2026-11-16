using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class FloorPlanTemplateApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public FloorPlanTemplateApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 平面図テンプレート一覧で有効なデータだけを取得できる
     */
    [Fact]
    public async Task GetFloorPlanTemplates_returns_active_templates()
    {
        await _database.ResetAsync();
        await SeedFloorPlanTemplatesAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/MFloorPlanTemplates/floorplan-templates");

        // 削除済みテンプレートが一覧から除外されることを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var floorPlanTemplates = await response.Content
            .ReadFromJsonAsync<List<FloorPlanViewModel>>();
        Assert.NotNull(floorPlanTemplates);
        Assert.Equal(
            FloorPlanTemplateApiCases.ListFloorPlanTemplates
                .Where(testCase => !testCase.Deleted)
                .Select(testCase => testCase.Name),
            floorPlanTemplates.Select(template => template.Name));
    }

    /**
     * 認証されていない場合は平面図テンプレート一覧を取得できない
     */
    [Fact]
    public async Task GetFloorPlanTemplates_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/MFloorPlanTemplates/floorplan-templates");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task SeedFloorPlanTemplatesAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        foreach (var testCase in FloorPlanTemplateApiCases.ListFloorPlanTemplates)
        {
            db.MFloorPlanTemplates.Add(new MFloorPlanTemplate
            {
                Id = testCase.Id,
                WallNumber = 4,
                EntrancePositionNumber = 1,
                FloorPlanTemplateName = testCase.Name,
                DeleteFlag = testCase.Deleted,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            });
        }

        await db.SaveChangesAsync();
    }

    public void Dispose() => _factory.Dispose();
}
