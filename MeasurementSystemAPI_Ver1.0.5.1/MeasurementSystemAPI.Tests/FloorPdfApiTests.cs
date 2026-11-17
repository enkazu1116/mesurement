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

    /**
     * PDFアップロードの入力ケースごとに応答と保存状態を検証する
     */
    [Theory]
    [MemberData(nameof(UploadPdfCases))]
    public async Task UploadPdf_uses_cases_and_saves_only_valid_pdf(FloorPdfUploadApiCase testCase)
    {
        await _database.ResetAsync();
        var hierarchy = testCase.FloorId == 1
            ? await TestDatabaseSeed.SeedFloorPlanHierarchyAsync(_factory)
            : null;
        var floorId = hierarchy?.FloorId ?? testCase.FloorId;
        using var client = CreateAuthenticatedClient();
        using var form = new MultipartFormDataContent();
        var bytes = Enumerable.Repeat((byte)'P', testCase.ContentLength).ToArray();
        var fileContent = new ByteArrayContent(bytes);
        form.Add(fileContent, "file", testCase.FileName);
        form.Add(new StringContent(floorId.ToString()), "floorId");
        form.Add(new StringContent("original-floor.pdf"), "originalFileName");

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.PostAsync("/api/MFloorPdfs/upload-pdf", form);

        // 入力に応じた応答とPDFの保存状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var rows = await db.TFloorPdfs.AsNoTracking().ToListAsync();
        if (testCase.ExpectedStatus == 200)
        {
            var pdf = Assert.Single(rows);
            Assert.Equal(floorId, pdf.FloorId);
            Assert.Equal("original-floor.pdf", pdf.OriginalFilename);
            var storage = _factory.Services.GetRequiredService<ICloudObjectStorage>();
            Assert.IsType<InMemoryCloudObjectStorage>(storage)
                .Contains("test-pdf", $"floor-pdfs/{pdf.Filename}");
        }
        else
        {
            Assert.Empty(rows);
        }
    }

    /**
     * PDF URLを取得できる条件と未登録時の応答を検証する
     */
    [Theory]
    [MemberData(nameof(GetPdfUrlCases))]
    public async Task GetPdfUrl_returns_url_for_active_pdf(FloorPdfUrlApiCase testCase)
    {
        await _database.ResetAsync();
        if (testCase.Id != "missing-pdf")
        {
            await SeedPdfAsync(
                testCase.FloorId,
                "floor-10.pdf",
                testCase.Deleted);
        }
        using var client = CreateAuthenticatedClient();

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.GetAsync($"/api/MFloorPdfs/pdf-url?floorId={testCase.FloorId}");

        // PDF登録状態に応じたURLまたは未検出応答を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        if (testCase.ExpectedStatus == 200)
        {
            Assert.Equal("https://storage.test/test-pdf/floor-pdfs/floor-10.pdf",
                await response.Content.ReadAsStringAsync());
        }
    }

    /**
     * PDFファイル取得時に未登録・ファイル欠落・正常取得を区別する
     */
    [Theory]
    [MemberData(nameof(GetPdfCases))]
    public async Task GetPdf_returns_file_or_not_found(FloorPdfFileApiCase testCase)
    {
        await _database.ResetAsync();
        const string fileName = "download.pdf";
        if (testCase.HasDatabaseRecord)
        {
            await SeedPdfAsync(10, fileName);
        }
        if (testCase.HasStorageObject)
        {
            var storage = _factory.Services.GetRequiredService<ICloudObjectStorage>();
            await using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("test-pdf-content"));
            await storage.UploadAsync(
                storage.PdfBucket,
                $"floor-pdfs/{fileName}",
                content,
                "application/pdf");
        }
        using var client = CreateAuthenticatedClient();

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.GetAsync("/api/MFloorPdfs/10/pdf");

        // PDFの登録と実ファイルの有無に応じた結果を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        if (testCase.ExpectedStatus == 200)
        {
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("test-pdf-content", await response.Content.ReadAsStringAsync());
        }
    }

    /**
     * PDF削除の対象IDごとに論理削除状態と応答を検証する
     */
    [Theory]
    [MemberData(nameof(DeletePdfCases))]
    public async Task DeleteFloorPdf_uses_cases_and_marks_pdf_deleted(FloorPdfDeleteApiCase testCase)
    {
        await _database.ResetAsync();
        await SeedFloorPdfsAsync();
        using var client = CreateAuthenticatedClient();

        // MFloorPdfsControllerからAPIを呼び出し
        using var response = await client.PutAsync(
            $"/api/MFloorPdfs/delete-floor-pdf?floorPdfId={testCase.TargetId}", null);

        // PDF削除の応答とDBの論理削除状態を検証
        Assert.Equal((HttpStatusCode)testCase.ExpectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var pdf = await db.TFloorPdfs.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == testCase.TargetId);
        if (testCase.TargetId == 999)
        {
            Assert.Null(pdf);
        }
        else
        {
            Assert.NotNull(pdf);
            Assert.True(pdf.DeleteFlag);
        }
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

    private async Task SeedPdfAsync(int floorId, string fileName, bool deleted = false)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        db.TFloorPdfs.Add(new TFloorPdf
        {
            FloorId = floorId,
            Filename = fileName,
            DeleteFlag = deleted,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        });
        await db.SaveChangesAsync();
    }

    public static IEnumerable<object[]> UploadPdfCases =>
        FloorPdfApiCases.UploadPdf.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> GetPdfUrlCases =>
        FloorPdfApiCases.GetPdfUrl.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> GetPdfCases =>
        FloorPdfApiCases.GetPdf.Select(testCase => new object[] { testCase });

    public static IEnumerable<object[]> DeletePdfCases =>
        FloorPdfApiCases.DeletePdf.Select(testCase => new object[] { testCase });

    public void Dispose() => _factory.Dispose();
}
