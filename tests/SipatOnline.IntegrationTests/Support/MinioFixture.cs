using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.Learning.Infrastructure.Videos;
using Testcontainers.Minio;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>A test's own bucket in the one MinIO of the run, the S3 client the app would build for R2 and the matching options.</summary>
internal sealed class MinioFixture : IAsyncDisposable
{
    // stopped by Testcontainers when the run ends
    private static readonly Lazy<Task<MinioContainer>> Server = new(async () =>
    {
        var server = new MinioBuilder(TestImages.Minio).Build();
        await server.StartAsync();
        return server;
    });

    private MinioFixture(MinioContainer server, AmazonS3Client client)
    {
        Client = client;
        Options = new R2StorageOptions
        {
            ServiceUrl = server.GetConnectionString(),
            AccessKeyId = server.GetAccessKey(),
            SecretAccessKey = server.GetSecretKey(),
            Bucket = Bucket
        };
    }

    public string Bucket { get; } = $"videos-{Guid.NewGuid():N}";

    public AmazonS3Client Client { get; }

    public R2StorageOptions Options { get; }

    /// <summary>The settings that make the API use this bucket as <c>Provider=R2</c>.</summary>
    public IReadOnlyDictionary<string, string> ApiSettings => new Dictionary<string, string>
    {
        ["SipatOnline:VideoStorage:Provider"] = "R2",
        [$"{R2StorageOptions.SectionName}:ServiceUrl"] = Options.ServiceUrl,
        [$"{R2StorageOptions.SectionName}:AccessKeyId"] = Options.AccessKeyId,
        [$"{R2StorageOptions.SectionName}:SecretAccessKey"] = Options.SecretAccessKey,
        [$"{R2StorageOptions.SectionName}:Bucket"] = Options.Bucket
    };

    public static async Task<MinioFixture> StartAsync()
    {
        var server = await Server.Value;
        var client = new AmazonS3Client(
            new BasicAWSCredentials(server.GetAccessKey(), server.GetSecretKey()),
            new AmazonS3Config
            {
                ServiceURL = server.GetConnectionString(),
                ForcePathStyle = true,
                AuthenticationRegion = "auto",
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            });
        var fixture = new MinioFixture(server, client);
        await client.PutBucketAsync(new PutBucketRequest { BucketName = fixture.Bucket });
        return fixture;
    }

    public async Task<bool> ExistsAsync(string key)
    {
        try
        {
            await Client.GetObjectMetadataAsync(Bucket, key);
            return true;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<byte[]> ReadAsync(string key)
    {
        using var response = await Client.GetObjectAsync(Bucket, key);
        using var copy = new MemoryStream();
        await response.ResponseStream.CopyToAsync(copy);
        return copy.ToArray();
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        return ValueTask.CompletedTask;
    }
}
