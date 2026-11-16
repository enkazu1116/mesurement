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
     * 写真データが空の場合は追加を拒否する
     */
    [Theory]
    [MemberData(nameof(AddWindowPhotoCases))]
    public async Task AddWindowPhoto_rejects_empty_image(WindowPhotoViewModel testCase)
    {
        await _database.ResetAsync();
        using var client = CreateAuthenticatedClient();

        // WindowPhotoControllerからAPIを呼び出し
        using var response = await client.PostAsJsonAsync(
            "/api/WindowPhoto/add-windowphoto", testCase);

        // 写真データ未設定時の異常応答を検証
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("写真データが空です。", await response.Content.ReadAsStringAsync());
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        Assert.Empty(await db.Set<TWindowPhoto>().AsNoTracking().ToListAsync());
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

    public static IEnumerable<object[]> AddWindowPhotoCases =>
        WindowPhotoApiCases.AddWindowPhoto.Select(testCase => new object[] { testCase });

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestJwt.ForWorker());
        return client;
    }

    public void Dispose() => _factory.Dispose();
}
