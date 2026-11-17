using System.Collections.Concurrent;
using Google;
using MeasurementSystemAPI.Services;

namespace MeasurementSystemAPI.Tests;

/**
 * 統合テストでは外部クラウドに接続せず、オブジェクトの保存・取得を検証する
 */
public sealed class InMemoryCloudObjectStorage : ICloudObjectStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _objects = new();

    public string PdfBucket => "test-pdf";
    public string ImageBucket => "test-image";

    public async Task UploadAsync(
        string bucket,
        string objectName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _objects[ObjectKey(bucket, objectName)] = buffer.ToArray();
    }

    public Task<Stream> DownloadAsync(
        string bucket,
        string objectName,
        CancellationToken cancellationToken = default)
    {
        if (!_objects.TryGetValue(ObjectKey(bucket, objectName), out var bytes))
        {
            throw new GoogleApiException("Cloud Storage", "Object not found")
            {
                HttpStatusCode = System.Net.HttpStatusCode.NotFound
            };
        }

        return Task.FromResult<Stream>(new MemoryStream(bytes, writable: false));
    }

    public Task<string> CreateReadUrlAsync(
        string bucket,
        string objectName,
        TimeSpan? lifetime = null) =>
        Task.FromResult($"https://storage.test/{bucket}/{objectName}");

    public bool Contains(string bucket, string objectName) =>
        _objects.ContainsKey(ObjectKey(bucket, objectName));

    private static string ObjectKey(string bucket, string objectName) =>
        $"{bucket}/{objectName}";
}
