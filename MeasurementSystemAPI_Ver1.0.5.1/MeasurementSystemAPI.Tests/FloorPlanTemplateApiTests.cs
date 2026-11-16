using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models;
using Microsoft.EntityFrameworkCore;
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

    /**
     * ID指定で平面図テンプレートと無効セル一覧を取得できる
     */
    [Fact]
    public async Task GetFloorPlanTemplate_returns_template_and_disabled_cells()
    {
        await _database.ResetAsync();
        await SeedTemplateWithGraphAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/MFloorPlanTemplates/floorplan-template?id=1");

        // 指定テンプレートの基本情報と関連情報を検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var template = await response.Content.ReadFromJsonAsync<FloorPlanViewModel>();
        Assert.NotNull(template);
        Assert.Equal("テンプレート", template.Name);
        var disabledCell = Assert.Single(template.DisabledCells);
        Assert.Equal(2, disabledCell.RowNumber);
        Assert.Equal(3, disabledCell.ColNumber);
        var window = Assert.Single(template.Windows);
        Assert.Equal(1, window.WindowNumber);
    }

    /**
     * 存在しないIDの平面図テンプレートはNotFoundになる
     */
    [Fact]
    public async Task GetFloorPlanTemplate_missing_id_returns_not_found()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/MFloorPlanTemplates/floorplan-template?id=999");

        // 対象データがないことを検証
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /**
     * 平面図テンプレート追加ケースごとに基本情報と無効セルを検証する
     */
    [Theory]
    [MemberData(nameof(AddFloorPlanTemplateCases))]
    public async Task AddFloorPlanTemplate_uses_cases_and_persists_template(
        FloorPlanTemplateWriteApiCase testCase)
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync(
            "/api/MFloorPlanTemplates/add-floorplantemplate", CreateRequest(testCase));

        // 期待するHTTP結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var templates = await db.MFloorPlanTemplates.AsNoTracking().ToListAsync();
        if (testCase.ExpectedStatus == 200)
        {
            var template = Assert.Single(templates);
            Assert.Equal(testCase.Name, template.FloorPlanTemplateName);
            Assert.Equal(testCase.WallNumber, template.WallNumber);
            var cell = await db.TFloorPlanTemplateDisabledCells.AsNoTracking()
                .SingleOrDefaultAsync(row => !row.DeleteFlag);
            if (testCase.DisabledRow == 0)
            {
                Assert.Null(cell);
            }
            else
            {
                Assert.NotNull(cell);
                Assert.Equal(testCase.DisabledRow, cell.RowNumber);
                Assert.Equal(testCase.DisabledCol, cell.ColNumber);
            }
        }
        else
        {
            Assert.Empty(templates);
            Assert.Empty(await db.TFloorPlanTemplateDisabledCells.AsNoTracking().ToListAsync());
        }
    }

    /**
     * 平面図テンプレート編集で既存無効セルを論理削除し新しい一覧に置き換える
     */
    [Theory]
    [MemberData(nameof(EditFloorPlanTemplateCases))]
    public async Task EditFloorPlanTemplate_replaces_disabled_cells(FloorPlanTemplateWriteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedTemplateWithGraphAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync(
            "/api/MFloorPlanTemplates/edit-floorplantemplate", CreateRequest(testCase));

        // 更新結果と無効セルの置換を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        if (testCase.ExpectedStatus == 200)
        {
            var template = await db.MFloorPlanTemplates.AsNoTracking()
                .SingleAsync(row => row.Id == testCase.TargetId);
            Assert.Equal(testCase.Name, template.FloorPlanTemplateName);
            Assert.Equal("integration-worker", template.UpdateUser);
            var activeCell = await db.TFloorPlanTemplateDisabledCells.AsNoTracking()
                .SingleAsync(row => !row.DeleteFlag);
            Assert.Equal(testCase.DisabledRow, activeCell.RowNumber);
            Assert.Equal(testCase.DisabledCol, activeCell.ColNumber);
            Assert.Single(await db.TFloorPlanTemplateDisabledCells.AsNoTracking()
                .Where(row => row.DeleteFlag).ToListAsync());
        }
        else
        {
            Assert.Equal("テンプレート", (await db.MFloorPlanTemplates
                .AsNoTracking().SingleAsync(row => row.Id == 1)).FloorPlanTemplateName);
            Assert.Single(await db.TFloorPlanTemplateDisabledCells.AsNoTracking()
                .Where(row => !row.DeleteFlag).ToListAsync());
        }
    }

    /**
     * 平面図テンプレート削除で無効セル・窓テンプレート・配置も論理削除する
     */
    [Theory]
    [MemberData(nameof(DeleteFloorPlanTemplateCases))]
    public async Task DeleteFloorPlanTemplate_uses_cases_and_soft_deletes_related_rows(
        FloorPlanTemplateDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedTemplateWithGraphAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPlanTemplatesControllerからAPIを呼び出し
        using var response = await client.PutAsync(
            $"/api/MFloorPlanTemplates/delete-floorplantemplate?id={testCase.TargetId}", null);

        // テンプレートと関連データの論理削除を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var template = await db.MFloorPlanTemplates.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.TargetId);
        if (testCase.TargetId == 999)
        {
            Assert.Null(template);
            Assert.False((await db.MWindowNumberTemplates.AsNoTracking().SingleAsync()).DeleteFlag);
            Assert.False((await db.TWindowPlacementTemplates.AsNoTracking().SingleAsync()).DeleteFlag);
        }
        else
        {
            Assert.NotNull(template);
            Assert.True(template.DeleteFlag);
            Assert.True((await db.TFloorPlanTemplateDisabledCells.AsNoTracking().SingleAsync()).DeleteFlag);
            Assert.True((await db.MWindowNumberTemplates.AsNoTracking().SingleAsync()).DeleteFlag);
            Assert.True((await db.TWindowPlacementTemplates.AsNoTracking().SingleAsync()).DeleteFlag);
        }
    }

    public static IEnumerable<object[]> AddFloorPlanTemplateCases =>
        FloorPlanTemplateApiCases.AddFloorPlanTemplate.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditFloorPlanTemplateCases =>
        FloorPlanTemplateApiCases.EditFloorPlanTemplate.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteFloorPlanTemplateCases =>
        FloorPlanTemplateApiCases.DeleteFloorPlanTemplate.Select(testCase => new object[] { testCase });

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

    private static FloorPlanViewModel CreateRequest(FloorPlanTemplateWriteApiCase testCase)
    {
        return new FloorPlanViewModel
        {
            Id = testCase.TargetId,
            Name = testCase.Name,
            WallNumber = testCase.WallNumber,
            EntrancePositionNumber = testCase.EntrancePositionNumber,
            InsertUser = "test-request",
            InsertDateTime = string.Empty,
            UpdateUser = "test-request",
            UpdateDateTime = string.Empty,
            DisabledCells = testCase.DisabledRow == 0
                ? new List<DisabledCellViewModel>()
                : new List<DisabledCellViewModel>
                {
                    new()
                    {
                        RowNumber = testCase.DisabledRow,
                        ColNumber = testCase.DisabledCol,
                        DeleteFlag = false
                    }
                }
        };
    }

    private async Task SeedTemplateWithGraphAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.MFloorPlanTemplates.Add(new MFloorPlanTemplate
        {
            Id = 1,
            WallNumber = 4,
            EntrancePositionNumber = 1,
            FloorPlanTemplateName = "テンプレート",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        db.TFloorPlanTemplateDisabledCells.Add(new TFloorPlanTemplateDisabledCell
        {
            Id = 1,
            FloorPlanTemplateId = 1,
            RowNumber = 2,
            ColNumber = 3,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        db.MWindowNumberTemplates.Add(new MWindowNumberTemplate
        {
            Id = 1,
            FloorPlanTemplateId = 1,
            WindowNumber = 1,
            WallNumber = 1,
            PositionNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
        db.TWindowPlacementTemplates.Add(new TWindowPlacementTemplate
        {
            WindowNumberTemplateId = 1,
            CellRow = 1,
            CellCol = 1,
            EdgeType = 1,
            PositionIndex = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    public void Dispose() => _factory.Dispose();
}
