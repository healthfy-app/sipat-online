using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Learning.Videos;

/// <summary>
/// A video of a few bytes and the storage over a bucket of MinIO that the R2 storage tests share.
/// </summary>
public abstract class R2VideoStorageScene
{
    private protected static R2PlatformCourseVideoStorage CreateStorage(MinioFixture minio) =>
        new(minio.Client, minio.Options, TimeProvider.System);
}
