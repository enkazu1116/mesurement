using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeasurementSystemAPI;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeasurementSystemAPI.Tests;

[Collection(PostgreSqlCollection.Name)]
public sealed class FloorPdfApiTests : IClassFixture<PostgreSqlFixture>, IDisposable
{
    private readonly PostgreSqlFixture _database;
    private readonly ApiTestFactory _factory;

    public FloorPdfApiTests(PostgreSqlFixture database)
    {
        _database = database;
        _factory = new ApiTestFactory(database.ConnectionString);
    }

    /**
     * 階層PDF一覧から削除済みPDFを除外して取得できる
     */
    [Fact]
    public async Task GetFloorPdfs_returns_active_pdf_records()
    {
        await _database.ResetAsync();
        await SeedFloorPdfsAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MFloorPdfs/floor-pdfs?floorId=1");

        // 有効なPDF情報が返されることを検証
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var floorPdfs = await response.Content.ReadFromJsonAsync<List<FloorPdfViewModel>>();
        Assert.NotNull(floorPdfs);
        var pdf = Assert.Single(floorPdfs);
        Assert.Equal(10, pdf.FloorId);
        Assert.Equal("floor-10.pdf", pdf.FileName);
    }

    /**
     * 未認証では階層PDF一覧を取得できない
     */
    [Fact]
    public async Task GetFloorPdfs_without_authentication_returns_unauthorized()
    {
        await _database.ResetAsync();
        using var client = _factory.CreateClient();

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MFloorPdfs/floor-pdfs?floorId=1");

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

    private async Task SeedFloorPdfsAsync()
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        foreach (var testCase in FloorPdfApiCases.ListFloorPdfs)
        {
            db.TFloorPdfs.Add(new TFloorPdf
            {
                Id = testCase.Id,
                FloorId = testCase.FloorId,
                Filename = testCase.FileName,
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
