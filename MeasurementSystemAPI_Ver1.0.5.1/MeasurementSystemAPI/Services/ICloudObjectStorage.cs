namespace MeasurementSystemAPI.Services;

public interface ICloudObjectStorage
{
    string PdfBucket { get; }
    string ImageBucket { get; }

    Task UploadAsync(
        string bucket,
        string objectName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<Stream> DownloadAsync(
        string bucket,
        string objectName,
        CancellationToken cancellationToken = default);

    Task<string> CreateReadUrlAsync(
        string bucket,
        string objectName,
        TimeSpan? lifetime = null);
}
