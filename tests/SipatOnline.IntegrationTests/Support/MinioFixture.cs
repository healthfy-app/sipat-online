using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>A test's own bucket in the one MinIO of the run, the S3 client the app would build for R2 and the matching options.</summary>
internal sealed class MinioFixture : IAsyncDisposable
{
    private const ushort Port = 9000;

    /// <summary>Who enters the server of the tests, and with what: it lives on this machine only while they run.</summary>
    private const string Key = "minioadmin";

    // stopped by Testcontainers when the run ends
    private static readonly Lazy<Task<IContainer>> Server = new(async () =>
    {
        var server = new ContainerBuilder(TestImages.Minio)
            .WithCommand("server", "/data")
            .WithEnvironment("MINIO_ROOT_USER", Key)
            .WithEnvironment("MINIO_ROOT_PASSWORD", Key)
            .WithPortBinding(Port, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(Port).ForPath("/minio/health/ready")))
            .Build();
        await server.StartAsync();
        return server;
    });

    private MinioFixture(string serviceUrl, AmazonS3Client client)
    {
        Client = client;
        Options = new R2StorageOptions { ServiceUrl = serviceUrl, AccessKeyId = Key, SecretAccessKey = Key, Bucket = Bucket };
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
        var serviceUrl = $"http://{server.Hostname}:{server.GetMappedPublicPort(Port)}";
        var client = new AmazonS3Client(
            new BasicAWSCredentials(Key, Key),
            new AmazonS3Config
            {
                ServiceURL = serviceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = "auto",
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            });
        var fixture = new MinioFixture(serviceUrl, client);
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
