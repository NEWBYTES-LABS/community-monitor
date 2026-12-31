namespace CommunityMonitor.Api.Storage;

public sealed record EvidenceObjectMeta(long ContentLength, string ContentType);

public interface IEvidenceStorage
{

    (string Url, string Key) CreateUploadUrl(Guid reportId, string contentType);

    Task<EvidenceObjectMeta?> GetObjectMetaAsync(string key, CancellationToken ct = default);
}

public sealed class S3EvidenceStorage : IEvidenceStorage
{
    private readonly string _bucket;
    private readonly string _basePath;
    private readonly Amazon.S3.AmazonS3Client _client;

    public S3EvidenceStorage(IConfiguration config)
    {
        _bucket = config["AWS_S3_BUCKET_NAME"]
            ?? throw new InvalidOperationException("AWS_S3_BUCKET_NAME required");
        _basePath = (config["AWS_BASE_PATH"] ?? string.Empty).Trim('/');
        _client = BuildClient();
    }

    public (string Url, string Key) CreateUploadUrl(Guid reportId, string contentType)
    {
        var prefix = _basePath.Length > 0 ? $"{_basePath}/" : string.Empty;
        var key = $"{prefix}reports/{reportId}/{Guid.NewGuid():N}{ExtensionFor(contentType)}";

        var url = _client.GetPreSignedURL(new Amazon.S3.Model.GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = key,
            Verb = Amazon.S3.HttpVerb.PUT,
            Expires = DateTime.UtcNow.AddMinutes(15),
            ContentType = contentType,
        });
        return (url, key);
    }

    public async Task<EvidenceObjectMeta?> GetObjectMetaAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var meta = await _client.GetObjectMetadataAsync(_bucket, key, ct);
            return new EvidenceObjectMeta(meta.ContentLength, meta.Headers.ContentType);
        }
        catch (Amazon.S3.AmazonS3Exception ex) when (
            ex.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Forbidden)
        {
            return null;
        }
    }

    private static Amazon.S3.AmazonS3Client BuildClient()
    {
        var endpoint = Environment.GetEnvironmentVariable("S3_ENDPOINT");
        if (!string.IsNullOrEmpty(endpoint))
        {
            var keyId = Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID")
                ?? throw new InvalidOperationException("AWS_ACCESS_KEY_ID required with S3_ENDPOINT");
            var secret = Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY")
                ?? throw new InvalidOperationException("AWS_SECRET_ACCESS_KEY required with S3_ENDPOINT");
            return new Amazon.S3.AmazonS3Client(keyId, secret,
                new Amazon.S3.AmazonS3Config { ServiceURL = endpoint, ForcePathStyle = true });
        }
        return new Amazon.S3.AmazonS3Client();
    }

    private static string ExtensionFor(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "application/pdf" => ".pdf",
        _ => ".bin",
    };
}
