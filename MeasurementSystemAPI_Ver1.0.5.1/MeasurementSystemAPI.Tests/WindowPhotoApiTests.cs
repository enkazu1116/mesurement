using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class WindowPhotoApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public WindowPhotoApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 写真が登録されていない場合は空の一覧を取得できる
     */
    [Fact]
    public async Task GetWindowPhotos_returns_empty_list_when_no_photos_exist()
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/WindowPhoto/get-windowphotos?windowNumberId=1");

        // 写真がない場合の空一覧を検証
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected {HttpStatusCode.OK}, actual {response.StatusCode}: {body}");
        var photos = await response.Content.ReadFromJsonAsync<List<WindowPhotoViewModel>>();
        Assert.NotNull(photos);
        Assert.Empty(photos);
    }

    /**
     * 写真一覧では削除済みを除外し、保存済み画像の読み取りURLを返す
     */
    [Fact]
    public async Task GetWindowPhotos_returns_active_photos_with_storage_urls()
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        var windowNumberId = await SeedWindowPhotosAsync(hierarchy.FloorPlanId);
        using var client = CreateAuthenticatedClient();

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            $"/api/WindowPhoto/get-windowphotos?windowNumberId={windowNumberId}");

        // 有効な写真だけと対応するURLを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var photos = await response.Content.ReadFromJsonAsync<List<WindowPhotoViewModel>>();
        Assert.NotNull(photos);
        var photo = Assert.Single(photos);
        Assert.Equal("https://storage.test/test-image/WindowPhotos/" +
            $"{windowNumberId}/active-photo_small.jpg", photo.PhotoUrl);
    }

    /**
     * 写真データが空の場合は追加を拒否する
     */
    [Theory]
    [MemberData(nameof(AddWindowPhotoCases))]
    public async Task AddWindowPhoto_uses_cases_and_persists_valid_photo(WindowPhotoAddApiCase testCase)
    {
        await _database.ResetAsync();
        var windowNumberId = 0;
        if (testCase.ExpectedStatus == 200)
        {
            var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
            windowNumberId = await SeedWindowNumberAsync(hierarchy.FloorPlanId);
        }
        using var client = CreateAuthenticatedClient();
        var request = new WindowPhotoViewModel
        {
            WindowNumberId = windowNumberId == 0 ? testCase.WindowNumberId : windowNumberId,
            Image = testCase.Image,
            InsertUser = "test-upload"
        };

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync(
            "/api/WindowPhoto/add-windowphoto", request);

        // 入力に応じた応答と写真のDB登録状態を検証
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == (HttpStatusCode)testCase.ExpectedStatus,
            $"{testCase.Id}: expected {(HttpStatusCode)testCase.ExpectedStatus}, actual {response.StatusCode}: {responseBody}");
        if (testCase.ExpectedMessage is not null)
        {
            Assert.Contains(testCase.ExpectedMessage, responseBody);
        }
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var photos = await db.Set<TWindowPhoto>().AsNoTracking().ToListAsync();
        if (testCase.ExpectedStatus == 200)
        {
            var photo = Assert.Single(photos);
            Assert.Equal(windowNumberId, photo.WindowNumberId);
            Assert.False(photo.DeleteFlag);
            var storage = Assert.IsType<InMemoryCloudObjectStorage>(
                _factory.Services.GetRequiredService<ICloudObjectStorage>());
            Assert.True(storage.Contains(
                storage.ImageBucket,
                $"WindowPhotos/{windowNumberId}/{photo.FileName}.jpg"));
            Assert.True(storage.Contains(
                storage.ImageBucket,
                $"WindowPhotos/{windowNumberId}/{photo.FileName}_small.jpg"));
        }
        else
        {
            Assert.Empty(photos);
        }
    }

    /**
     * 未認証では写真一覧を取得できない
     */
    [Fact]
    public async Task GetWindowPhotos_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.GetAsync(
            "/api/WindowPhoto/get-windowphotos?windowNumberId=1");

        // 未認証のためアクセスが拒否されることを検証
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /**
     * 写真削除ケースごとに応答と論理削除対象を検証する
     */
    [Theory]
    [MemberData(nameof(DeleteWindowPhotosCases))]
    public async Task DeleteWindowPhotos_uses_cases_and_soft_deletes_active_photos(
        WindowPhotoDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory);
        await SeedWindowPhotosAsync(hierarchy.FloorPlanId);
        using var client = CreateAuthenticatedClient();
        var request = testCase.PhotoIds
            .Select(id => new WindowPhotoViewModel { Id = id })
            .ToList();

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync(
            "/api/WindowPhoto/delete-windowphotos", request);

        // 入力一覧に応じた応答と論理削除状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var photos = await db.Set<TWindowPhoto>().AsNoTracking()
            .OrderBy(photo => photo.Id)
            .ToListAsync();
        Assert.Equal(2, photos.Count);
        var activePhoto = Assert.Single(photos, photo => photo.Id == 1);
        var deletedPhoto = Assert.Single(photos, photo => photo.Id == 2);
        Assert.Equal(
            testCase.ExpectedStatus == 200 && testCase.PhotoIds.Contains(1),
            activePhoto.DeleteFlag);
        Assert.True(deletedPhoto.DeleteFlag);
    }

    public static IEnumerable<object[]> AddWindowPhotoCases =>
        WindowPhotoApiCases.AddWindowPhoto.Select(testCase => new object[] { testCase });

    private async Task<int> SeedWindowNumberAsync(int floorPlanId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = new MWindowNumber
        {
            FloorPlanId = floorPlanId,
            WindowNumber = 1,
            WallNumber = 1,
            PositionNumber = 1,
            CompleteFlag = false,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MWindowNumbers.Add(windowNumber);
        await db.SaveChangesAsync();
        return windowNumber.Id;
    }

    public static IEnumerable<object[]> DeleteWindowPhotosCases =>
        WindowPhotoApiCases.DeleteWindowPhotos.Select(testCase => new object[] { testCase });

    private async Task<int> SeedWindowPhotosAsync(int floorPlanId)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var windowNumber = new MWindowNumber
        {
            FloorPlanId = floorPlanId,
            WindowNumber = 1,
            WallNumber = 1,
            PositionNumber = 1,
            CompleteFlag = false,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MWindowNumbers.Add(windowNumber);
        await db.SaveChangesAsync();
        db.Set<TWindowPhoto>().AddRange(
            CreatePhoto(1, windowNumber.Id, "active-photo", false, now),
            CreatePhoto(2, windowNumber.Id, "deleted-photo", true, now));
        await db.SaveChangesAsync();
        return windowNumber.Id;
    }

    private static TWindowPhoto CreatePhoto(
        int id,
        int windowNumberId,
        string fileName,
        bool deleted,
        DateTime now) =>
        new()
        {
            Id = id,
            WindowNumberId = windowNumberId,
            FileName = fileName,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    public void Dispose() => _factory.Dispose();
}
