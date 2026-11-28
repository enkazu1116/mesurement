using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class BuildingApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public BuildingApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 現場の棟一覧から削除済み棟を除き、棟番号で並べて取得できる
     */
    [Fact]
    public async Task GetBuildingsOfSite_returns_active_buildings_in_number_order()
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MBuildings/buildings-site?siteId=1");

        // 有効な棟が棟番号順に返されることを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var buildings = await response.Content.ReadFromJsonAsync<List<BuildingViewModel>>();
        Assert.NotNull(buildings);
        Assert.Equal(
            BuildingApiCases.ListBuildings
                .Where(testCase => !testCase.Deleted)
                .OrderBy(testCase => testCase.BuildingNumber)
                .Select(testCase => testCase.Name),
            buildings.Select(building => building.BuildingName));
    }

    /**
     * 未認証では棟一覧を取得できない
     */
    [Fact]
    public async Task GetBuildingsOfSite_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MBuildings/buildings-site?siteId=1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 棟追加ケースごとにレスポンスとDB登録内容を検証する
     */
    [Theory]
    [MemberData(nameof(AddBuildingCases))]
    public async Task AddBuilding_uses_cases_and_persists_expected_row(BuildingWriteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();
        var query = new Dictionary<string, string?>
        {
            ["siteId"] = "1",
            ["buildingNumber"] = testCase.BuildingNumber.ToString(),
            ["buildingName"] = testCase.BuildingName
        };

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            "/api/MBuildings/add-building?" + QueryString(query), null);

        // 期待する結果とDBへの影響を検証
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == (HttpStatusCode)testCase.ExpectedStatus,
            $"Expected {(HttpStatusCode)testCase.ExpectedStatus}, actual {response.StatusCode}: {body}");
        if (testCase.ExpectedMessage is not null)
        {
            Assert.Contains(testCase.ExpectedMessage, body);
        }

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var rows = await db.MBuildings.AsNoTracking().ToListAsync();
        if (testCase.ExpectedStatus == (int)HttpStatusCode.OK)
        {
            Assert.Equal(4, rows.Count);
            var inserted = Assert.Single(rows, row => row.BuildingNumber == testCase.BuildingNumber
                && row.BuildingName == testCase.BuildingName);
            Assert.Equal(1, inserted.SiteId);
            Assert.False(inserted.DeleteFlag);
        }
        else
        {
            Assert.Equal(3, rows.Count);
        }
    }

    /**
     * 棟挿入ケースごとに入力拒否と既存棟番号への影響がないことを検証する
     */
    [Theory]
    [MemberData(nameof(InsertBuildingBeforeCases))]
    public async Task InsertBuildingBefore_uses_cases_and_preserves_rows(
        BuildingInsertApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();
        var query = new Dictionary<string, string?>
        {
            ["buildingId"] = testCase.BuildingId.ToString(),
            ["insertBuildingNumber"] = testCase.BuildingNumber.ToString(),
            ["insertBuildingName"] = testCase.BuildingName
        };

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.PostAsync(
            "/api/MBuildings/insert-building-before?" + QueryString(query), null);

        // 現在のAPI結果と既存棟の変更有無を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        if (testCase.ExpectedMessage is not null)
        {
            Assert.Contains(testCase.ExpectedMessage, body);
        }
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var buildings = await db.MBuildings.AsNoTracking()
            .OrderBy(building => building.Id)
            .ToListAsync();
        Assert.Equal(3, buildings.Count);
        Assert.Equal(new[] { 2, 1, 3 }, buildings.Select(building => building.BuildingNumber));
    }

    /**
     * 棟編集ケースごとにレスポンスと更新結果を検証する
     */
    [Theory]
    [MemberData(nameof(EditBuildingCases))]
    public async Task EditBuilding_uses_cases_and_persists_expected_row(BuildingWriteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();
        var request = new BuildingViewModel
        {
            Id = testCase.TargetId,
            BuildingNumber = testCase.BuildingNumber,
            BuildingName = testCase.BuildingName
        };

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.PutAsJsonAsync("/api/MBuildings/edit-building", request);

        // 期待する結果と棟マスタの状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MBuildings.AsNoTracking()
            .SingleOrDefaultAsync(building => building.Id == testCase.TargetId);
        if (testCase.ExpectedStatus == (int)HttpStatusCode.OK)
        {
            Assert.NotNull(row);
            Assert.Equal(testCase.BuildingNumber, row.BuildingNumber);
            Assert.Equal(testCase.BuildingName, row.BuildingName);
            Assert.Equal("integration-worker", row.UpdateUser);
        }
        else if (testCase.TargetId == 999)
        {
            Assert.Null(row);
        }
        else
        {
            Assert.NotNull(row);
            if (testCase.TargetId == 3)
            {
                Assert.Equal(3, row.BuildingNumber);
                Assert.Equal("削除済み棟", row.BuildingName);
                Assert.True(row.DeleteFlag);
            }
            else
            {
                Assert.Equal(2, row.BuildingNumber);
                Assert.Equal("棟2", row.BuildingName);
                Assert.False(row.DeleteFlag);
            }
        }
    }

    /**
     * 棟複製ケースごとに複製棟と採番を検証する
     */
    [Theory]
    [MemberData(nameof(CopyBuildingCases))]
    public async Task CopyBuilding_creates_copy_with_expected_number(BuildingCopyApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();
        string path = testCase.Id == "copy-append"
            ? $"/api/MBuildings/copy-building-append?sourceBuildingId={testCase.SourceBuildingId}" +
              $"&newBuildingNumber={testCase.NewBuildingNumber}&newBuildingName={Uri.EscapeDataString(testCase.NewBuildingName)}"
            : $"/api/MBuildings/copy-building-insertbefore?sourceBuildingId={testCase.SourceBuildingId}" +
              $"&newBuildingNumber={testCase.NewBuildingNumber}&anchorBuildingNumber={testCase.AnchorBuildingNumber}" +
              $"&newBuildingName={Uri.EscapeDataString(testCase.NewBuildingName)}";

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.PostAsync(path, null);

        // 複製処理の結果を検証
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected {HttpStatusCode.OK}, actual {response.StatusCode}: {body}");
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var copiedBuilding = await db.MBuildings.AsNoTracking()
            .SingleAsync(building => building.BuildingName == testCase.NewBuildingName);
        Assert.Equal(testCase.NewBuildingNumber, copiedBuilding.BuildingNumber);
        Assert.Equal(1, copiedBuilding.SiteId);
        Assert.False(copiedBuilding.DeleteFlag);
        if (testCase.Id == "copy-insert-before")
        {
            var source = await db.MBuildings.AsNoTracking()
                .SingleAsync(building => building.Id == testCase.SourceBuildingId);
            Assert.Equal(3, source.BuildingNumber);
        }
    }

    /**
     * 棟削除ケースごとに論理削除の結果を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteBuildingCases))]
    public async Task DeleteBuilding_uses_cases_and_soft_deletes_row(BuildingDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedBuildingsAsync();
        using var client = CreateAuthenticatedClient();

        // MBuildingsControllerからAPIを呼び出し
        using var response = await client.PutAsync(
            $"/api/MBuildings/delete-building?buildingId={testCase.TargetId}", null);

        // 期待するHTTP結果と論理削除状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var row = await db.MBuildings.AsNoTracking()
            .SingleOrDefaultAsync(building => building.Id == testCase.TargetId);
        if (testCase.TargetId == 999)
        {
            Assert.Null(row);
        }
        else
        {
            Assert.NotNull(row);
            Assert.True(row.DeleteFlag);
            Assert.Equal("integration-worker", row.UpdateUser);
        }
    }

    public static IEnumerable<object[]> AddBuildingCases =>
        BuildingApiCases.AddBuilding.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> InsertBuildingBeforeCases =>
        BuildingApiCases.InsertBuildingBefore.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> EditBuildingCases =>
        BuildingApiCases.EditBuilding.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeleteBuildingCases =>
        BuildingApiCases.DeleteBuilding.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> CopyBuildingCases =>
        BuildingApiCases.CopyBuilding.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    private static string QueryString(Dictionary<string, string?> values) =>
        string.Join("&", values
            .Where(pair => pair.Value is not null)
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value!)}"));

    private async Task SeedBuildingsAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var customer = new MCustomer
        {
            Id = 1,
            Name = "テスト顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MSites.Add(new MSite
        {
            Id = 1,
            Customer = customer,
            Name = "テスト現場",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        foreach (var testCase in BuildingApiCases.ListBuildings)
        {
            db.MBuildings.Add(new MBuilding
            {
                Id = testCase.Id,
                SiteId = 1,
                BuildingNumber = testCase.BuildingNumber,
                BuildingName = testCase.Name,
                DeleteFlag = testCase.Deleted,
                InsertUser = "test-seed",
                InsertDateTime = now,
                UpdateUser = "test-seed",
                UpdateDateTime = now
            });
        }

        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync(
            "SELECT setval(pg_get_serial_sequence('m_building', 'id'), (SELECT MAX(id) FROM m_building));");
    }

    public void Dispose() => _factory.Dispose();
}
