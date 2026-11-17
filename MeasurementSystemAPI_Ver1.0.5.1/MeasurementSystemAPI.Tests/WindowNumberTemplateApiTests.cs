using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class WindowNumberTemplateApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public WindowNumberTemplateApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 窓番号テンプレートを追加し、DB登録内容と取得結果を検証する
     */
    [Theory]
    [MemberData(nameof(AddWindowNumberTemplateCases))]
    public async Task AddWindowNumberTemplate_persists_template_and_placement(
        WindowNumberTemplateApiCase testCase)
    {
        await _database.ResetAsync();
        var floorPlanTemplateId = await SeedFloorPlanTemplateAsync();
        using var client = CreateAuthenticatedClient();
        var request = new List<WindowNumberViewModel>
        {
            new()
            {
                FloorPlanId = floorPlanTemplateId,
                WindowNumber = testCase.WindowNumber,
                EdgeType = testCase.EdgeType,
                PositionIndex = testCase.PositionIndex
            }
        };

        // MWindowNumberTemplatesControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync(
            "/api/MWindowNumberTemplates/add-windownumbertemplate", request);

        // テンプレートと配置が登録されたことを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = await db.MWindowNumberTemplates.AsNoTracking().SingleAsync();
        var placement = await db.TWindowPlacementTemplates.AsNoTracking().SingleAsync();
        Assert.Equal(testCase.WindowNumber, windowNumber.WindowNumber);
        Assert.Equal(floorPlanTemplateId, windowNumber.FloorPlanTemplateId);
        Assert.Equal(testCase.ExpectedCellRow, placement.CellRow);
        Assert.Equal(testCase.ExpectedCellCol, placement.CellCol);

        // 登録した配置をGET APIから取得できることを検証
        using var getResponse = await client.GetAsync(
            $"/api/MWindowNumberTemplates/get-windownumbertemplate?id={windowNumber.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var result = await getResponse.Content.ReadFromJsonAsync<WindowNumberViewModel>();
        Assert.NotNull(result);
        Assert.Equal(testCase.ExpectedCellRow, result.CellRow);
        Assert.Equal(testCase.ExpectedCellCol, result.CellCol);
        Assert.Equal(testCase.EdgeType == 0 ? 1 : testCase.EdgeType, result.EdgeType);
    }

    /**
     * 認証されていない場合は窓番号テンプレートを取得できない
     */
    [Fact]
    public async Task GetWindowNumberTemplate_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MWindowNumberTemplatesControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/MWindowNumberTemplates/get-windownumbertemplate?id=1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * テンプレート編集ケースごとに配置更新・論理削除・無視されるIDを検証する
     */
    [Theory]
    [MemberData(nameof(EditWindowNumberTemplateCases))]
    public async Task EditWindowNumberTemplate_uses_cases_and_updates_placement(
        WindowNumberTemplateEditApiCase testCase)
    {
        await _database.ResetAsync();
        var seeded = await SeedWindowNumberTemplateAsync();
        using var client = CreateAuthenticatedClient();
        List<WindowNumberViewModel> request = testCase.Id == "empty-update-list"
            ? []
            : new List<WindowNumberViewModel>
            {
                new()
                {
                    Id = testCase.WindowNumberTemplateId == 1
                        ? seeded.WindowNumberTemplateId
                        : testCase.WindowNumberTemplateId,
                    FloorPlanId = seeded.FloorPlanTemplateId,
                    WindowNumber = testCase.WindowNumber,
                    EdgeType = testCase.EdgeType,
                    PositionIndex = testCase.PositionIndex,
                    DeleteFlag = testCase.DeleteFlag
                }
            };

        // MWindowNumberTemplatesControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync(
            "/api/MWindowNumberTemplates/edit-windownumbertemplate", request);

        // テンプレートと配置の更新結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = await db.MWindowNumberTemplates.AsNoTracking()
            .SingleAsync(row => row.Id == seeded.WindowNumberTemplateId);
        var placement = await db.TWindowPlacementTemplates.AsNoTracking()
            .SingleAsync(row => row.WindowNumberTemplateId == seeded.WindowNumberTemplateId);
        if (testCase.Id == "update-position")
        {
            Assert.Equal(testCase.WindowNumber, windowNumber.WindowNumber);
            Assert.False(windowNumber.DeleteFlag);
            Assert.Equal(testCase.EdgeType, placement.EdgeType);
            Assert.Equal(testCase.PositionIndex, placement.PositionIndex);
            Assert.False(placement.DeleteFlag);
        }
        else if (testCase.Id == "soft-delete-template")
        {
            Assert.True(windowNumber.DeleteFlag);
            Assert.True(placement.DeleteFlag);
        }
        else
        {
            Assert.Equal(1, windowNumber.WindowNumber);
            Assert.False(windowNumber.DeleteFlag);
            Assert.Equal(1, placement.EdgeType);
            Assert.Equal(3, placement.PositionIndex);
            Assert.False(placement.DeleteFlag);
        }
    }

    public static IEnumerable<object[]> AddWindowNumberTemplateCases =>
        WindowNumberTemplateApiCases.AddWindowNumberTemplate.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditWindowNumberTemplateCases =>
        WindowNumberTemplateApiCases.EditWindowNumberTemplate.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private async Task<int> SeedFloorPlanTemplateAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var floorPlanTemplate = new MFloorPlanTemplate
        {
            WallNumber = 4,
            EntrancePositionNumber = 1,
            FloorPlanTemplateName = "テスト平面図",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MFloorPlanTemplates.Add(floorPlanTemplate);
        await db.SaveChangesAsync();
        return floorPlanTemplate.Id;
    }

    private async Task<(int FloorPlanTemplateId, int WindowNumberTemplateId)> SeedWindowNumberTemplateAsync()
    {
        var floorPlanTemplateId = await SeedFloorPlanTemplateAsync();
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = new MWindowNumberTemplate
        {
            FloorPlanTemplateId = floorPlanTemplateId,
            WindowNumber = 1,
            WallNumber = 1,
            PositionNumber = 3,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MWindowNumberTemplates.Add(windowNumber);
        await db.SaveChangesAsync();
        db.TWindowPlacementTemplates.Add(new TWindowPlacementTemplate
        {
            WindowNumberTemplateId = windowNumber.Id,
            EdgeType = 1,
            PositionIndex = 3,
            CellRow = 1,
            CellCol = 3,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
        return (floorPlanTemplateId, windowNumber.Id);
    }

    public void Dispose() => _factory.Dispose();
}
