using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;

namespace MeasurementSystemAPI.Services;

public sealed class CloudObjectStorage : ICloudObjectStorage
{
    private readonly StorageClient _client = StorageClient.Create();
    private readonly UrlSigner _signer = UrlSigner.FromCredential(GoogleCredential.GetApplicationDefault());
    private readonly IConfiguration _configuration;

    public CloudObjectStorage(IConfiguration configuration) => _configuration = configuration;

    public string PdfBucket => Required("Storage:PdfBucket");
    public string ImageBucket => Required("Storage:ImageBucket");

    public Task UploadAsync(string bucket, string objectName, Stream content, string contentType, CancellationToken cancellationToken = default) =>
        _client.UploadObjectAsync(bucket, objectName, contentType, content, cancellationToken: cancellationToken);

    public async Task<Stream> DownloadAsync(string bucket, string objectName, CancellationToken cancellationToken = default)
    {
        var output = new MemoryStream();
        await _client.DownloadObjectAsync(bucket, objectName, output, cancellationToken: cancellationToken);
        output.Position = 0;
        return output;
    }

    public Task<string> CreateReadUrlAsync(string bucket, string objectName, TimeSpan? lifetime = null) =>
        _signer.SignAsync(bucket, objectName, lifetime ?? TimeSpan.FromMinutes(15));

    private string Required(string key) => _configuration[key] is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Missing configuration: {key}");
}
