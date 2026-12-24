using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Learning.Videos;

public sealed class R2PlatformCourseVideoStorageTests
{
    private static readonly byte[] Mp4 = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    [Fact]
    public void Key_layout_is_stable() =>
        Assert.Equal(
            "videos/0f8fad5bd9cb469fa16570867728950e/720p.mp4",
            R2PlatformCourseVideoStorage.KeyFor(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"), VideoRendition.Hd720));

    [DockerFact]
    public async Task Saves_opens_and_deletes_a_video()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);
        var id = Guid.NewGuid();

        var saved = await storage.SaveAsync(id, new MemoryStream(Mp4), "video/mp4", Mp4.Length, default);
        Assert.True(saved.IsSuccess);

        await using (var stream = await storage.OpenReadAsync(id, VideoRendition.Hd720, default))
        {
            Assert.NotNull(stream);
            using var copy = new MemoryStream();
            await stream!.CopyToAsync(copy);
            Assert.Equal(Mp4, copy.ToArray());
        }

        await storage.DeleteAsync(id, default);
        Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Hd720, default));
    }

    [DockerFact]
    public async Task Rejects_a_declared_size_that_does_not_match()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);
        var id = Guid.NewGuid();

        var result = await storage.SaveAsync(id, new MemoryStream(Mp4), "video/mp4", Mp4.Length + 1, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("learning.platform_course.video_content_invalid", result.Error.Code);
        Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Hd720, default));
    }

    [DockerFact]
    public async Task Signs_a_playback_url_that_downloads_the_file()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);
        var id = Guid.NewGuid();
        Assert.True((await storage.SaveAsync(id, new MemoryStream(Mp4), "video/mp4", Mp4.Length, default)).IsSuccess);

        var url = await storage.GetPlaybackUrlAsync(id, VideoRendition.Hd720, TimeSpan.FromHours(2), default);

        Assert.NotNull(url);
        Assert.Equal("http", url!.Scheme);
        // The SDK applies its own clock-skew correction, so the lifetime can differ from 2 h by a second.
        var expires = int.Parse(System.Web.HttpUtility.ParseQueryString(url.Query)["X-Amz-Expires"]!);
        Assert.InRange(expires, 7200, 7202);
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 3);
        using var response = await http.SendAsync(request);
        Assert.Equal(System.Net.HttpStatusCode.PartialContent, response.StatusCode);
        Assert.Equal(Mp4[..4], await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public void Key_layout_is_stable_for_480p() =>
        Assert.Equal(
            "videos/0f8fad5bd9cb469fa16570867728950e/480p.mp4",
            R2PlatformCourseVideoStorage.KeyFor(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"), VideoRendition.Sd480));

    [DockerFact]
    public async Task Keeps_both_renditions_apart()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);
        var id = Guid.NewGuid();
        var hd = Path.Combine(Path.GetTempPath(), $"sipat-hd-{Guid.NewGuid():N}.mp4");
        var sd = Path.Combine(Path.GetTempPath(), $"sipat-sd-{Guid.NewGuid():N}.mp4");
        await File.WriteAllBytesAsync(hd, [1, 1, 1, 1, 1]);
        await File.WriteAllBytesAsync(sd, [2, 2, 2]);
        try
        {
            await storage.SaveRenditionAsync(id, VideoRendition.Hd720, hd, default);
            await storage.SaveRenditionAsync(id, VideoRendition.Sd480, sd, default);
        }
        finally
        {
            File.Delete(hd);
            File.Delete(sd);
        }

        Assert.Equal(new byte[] { 1, 1, 1, 1, 1 }, await Read(storage, id, VideoRendition.Hd720));
        Assert.Equal(new byte[] { 2, 2, 2 }, await Read(storage, id, VideoRendition.Sd480));

        await storage.DeleteAsync(id, default);
        Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Hd720, default));
        Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Sd480, default));
    }

    [DockerFact]
    public async Task Signs_a_url_per_rendition()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);

        var url = await storage.GetPlaybackUrlAsync(Guid.NewGuid(), VideoRendition.Sd480, TimeSpan.FromHours(2), default);

        Assert.NotNull(url);
        Assert.EndsWith("/480p.mp4", url!.AbsolutePath);
    }

    [DockerFact]
    public async Task Reads_only_the_stretch_asked_for()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);
        var id = Guid.NewGuid();
        var bytes = Enumerable.Range(0, 1000).Select(index => (byte)(index % 251)).ToArray();
        var source = Path.Combine(Path.GetTempPath(), $"sipat-stretch-{Guid.NewGuid():N}.mp4");
        try
        {
            await File.WriteAllBytesAsync(source, bytes);
            await storage.SaveRenditionAsync(id, VideoRendition.Hd720, source, default);
        }
        finally
        {
            File.Delete(source);
        }

        await using (var whole = await storage.OpenRangeAsync(id, VideoRendition.Hd720, null, null, default))
        {
            Assert.Equal((0L, 999L, 1000L, 1000L), (whole!.From, whole.To, whole.TotalLength, whole.Length));
            Assert.Equal(bytes, await All(whole.Content));
        }

        await using (var middle = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 100, 199, default))
        {
            Assert.Equal((100L, 199L, 1000L, 100L), (middle!.From, middle.To, middle.TotalLength, middle.Length));
            Assert.Equal(bytes[100..200], await All(middle.Content));
        }

        // how a player asks for "from here on"
        await using (var onwards = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 900, null, default))
        {
            Assert.Equal((900L, 999L, 1000L), (onwards!.From, onwards.To, onwards.TotalLength));
            Assert.Equal(bytes[900..], await All(onwards.Content));
        }

        await using (var start = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 0, null, default))
        {
            Assert.Equal((0L, 999L, 1000L), (start!.From, start.To, start.TotalLength));
        }

        // an end beyond the file is trimmed to it
        await using (var trimmed = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 100, 5000, default))
        {
            Assert.Equal((100L, 999L, 1000L), (trimmed!.From, trimmed.To, trimmed.TotalLength));
            Assert.Equal(bytes[100..], await All(trimmed.Content));
        }

        await Assert.ThrowsAsync<VideoRangeNotSatisfiableException>(
            () => storage.OpenRangeAsync(id, VideoRendition.Hd720, 1000, null, default));

        Assert.Null(await storage.OpenRangeAsync(Guid.NewGuid(), VideoRendition.Hd720, 0, null, default));
        Assert.Null(await storage.OpenRangeAsync(id, VideoRendition.Sd480, null, null, default));

        // a stretch left in the middle (the viewer jumped elsewhere) does not hold the storage
        var abandoned = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 0, null, default);
        Assert.Equal(1, await abandoned!.Content.ReadAsync(new byte[1]));
        await abandoned.DisposeAsync();
        await storage.DeleteAsync(id, default);
        Assert.Null(await storage.OpenRangeAsync(id, VideoRendition.Hd720, null, null, default));
    }

    [DockerFact]
    public async Task Hands_a_video_over_from_the_copy_on_this_machine_before_going_to_the_bucket()
    {
        await using var minio = await MinioFixture.StartAsync();
        var copy = Path.Combine(Path.GetTempPath(), $"sipat-video-copy-{Guid.NewGuid():N}");
        try
        {
            var options = new R2StorageOptions
            {
                ServiceUrl = minio.Options.ServiceUrl,
                AccessKeyId = minio.Options.AccessKeyId,
                SecretAccessKey = minio.Options.SecretAccessKey,
                Bucket = minio.Options.Bucket,
                LocalCopyPath = copy
            };
            var storage = new R2PlatformCourseVideoStorage(minio.Client, options, TimeProvider.System);
            var inBucket = Enumerable.Range(0, 1000).Select(index => (byte)(index % 251)).ToArray();
            var onDisk = Enumerable.Range(0, 400).Select(index => (byte)(index % 97)).ToArray();

            // only in the copy (the bucket is out, or the object was removed since the last copy): the disk answers
            var copied = Guid.NewGuid();
            var copiedFile = Path.Combine(copy, "videos", copied.ToString("N"), "720p.mp4");
            Directory.CreateDirectory(Path.GetDirectoryName(copiedFile)!);
            await File.WriteAllBytesAsync(copiedFile, onDisk);
            await using (var whole = await storage.OpenRangeAsync(copied, VideoRendition.Hd720, null, null, default))
            {
                Assert.True(whole!.FromLocalCopy);
                Assert.Equal((0L, 399L, 400L), (whole.From, whole.To, whole.TotalLength));
                Assert.Equal(onDisk, await All(whole.Content));
            }

            await using (var middle = await storage.OpenRangeAsync(copied, VideoRendition.Hd720, 100, 199, default))
            {
                Assert.Equal((100L, 199L, 400L), (middle!.From, middle.To, middle.TotalLength));
                Assert.Equal(onDisk[100..200], await All(middle.Content));
            }

            var beyond = await Assert.ThrowsAsync<VideoRangeNotSatisfiableException>(
                () => storage.OpenRangeAsync(copied, VideoRendition.Hd720, 400, null, default));
            Assert.Equal(400, beyond.TotalLength);

            // a version the copy does not have yet comes from the bucket, as before
            var fresh = Guid.NewGuid();
            var source = Path.Combine(Path.GetTempPath(), $"sipat-fresh-{Guid.NewGuid():N}.mp4");
            try
            {
                await File.WriteAllBytesAsync(source, inBucket);
                await storage.SaveRenditionAsync(fresh, VideoRendition.Hd720, source, default);
            }
            finally
            {
                File.Delete(source);
            }

            await using (var fromBucket = await storage.OpenRangeAsync(fresh, VideoRendition.Hd720, 900, null, default))
            {
                Assert.False(fromBucket!.FromLocalCopy);
                Assert.Equal((900L, 999L, 1000L), (fromBucket.From, fromBucket.To, fromBucket.TotalLength));
                Assert.Equal(inBucket[900..], await All(fromBucket.Content));
            }

            // in neither: there is no such file
            Assert.Null(await storage.OpenRangeAsync(Guid.NewGuid(), VideoRendition.Hd720, 0, null, default));

            // a reader does not hold the copy back: the file can be replaced or removed while it is read
            var reading = await storage.OpenRangeAsync(copied, VideoRendition.Hd720, 0, null, default);
            File.Delete(copiedFile);
            Assert.Equal(onDisk, await All(reading!.Content));
            await reading.DisposeAsync();
            Assert.Null(await storage.OpenRangeAsync(copied, VideoRendition.Hd720, 0, null, default));
        }
        finally
        {
            if (Directory.Exists(copy))
            {
                Directory.Delete(copy, recursive: true);
            }
        }
    }

    [DockerFact]
    public async Task Puts_each_version_it_stores_in_the_copy_on_this_machine_right_then()
    {
        await using var minio = await MinioFixture.StartAsync();
        var copy = Path.Combine(Path.GetTempPath(), $"sipat-video-copy-{Guid.NewGuid():N}");
        var source = Path.Combine(Path.GetTempPath(), $"sipat-converted-{Guid.NewGuid():N}.mp4");
        try
        {
            R2StorageOptions Options(bool keep, long? margin = null)
            {
                var options = new R2StorageOptions
                {
                    ServiceUrl = minio.Options.ServiceUrl,
                    AccessKeyId = minio.Options.AccessKeyId,
                    SecretAccessKey = minio.Options.SecretAccessKey,
                    Bucket = minio.Options.Bucket,
                    LocalCopyPath = copy,
                    KeepLocalCopy = keep,
                    LocalCopyMinFreeBytes = 0
                };
                if (margin is { } bytes)
                {
                    options.LocalCopyMinFreeBytes = bytes;
                }

                return options;
            }

            var converted = Enumerable.Range(0, 5000).Select(index => (byte)(index % 251)).ToArray();
            await File.WriteAllBytesAsync(source, converted);
            var storage = new R2PlatformCourseVideoStorage(minio.Client, Options(keep: true), TimeProvider.System);

            // the conversion has just made the file: it goes to the bucket, and the copy has it at once
            var id = Guid.NewGuid();
            await storage.SaveRenditionAsync(id, VideoRendition.Hd720, source, default);
            await storage.SaveRenditionAsync(id, VideoRendition.Fhd1080, source, default);
            var folder = Path.Combine(copy, "videos", id.ToString("N"));
            Assert.Equal(converted, await File.ReadAllBytesAsync(Path.Combine(folder, "720p.mp4")));
            Assert.Equal(converted, await File.ReadAllBytesAsync(Path.Combine(folder, "1080p.mp4")));
            Assert.Empty(Directory.GetFiles(folder, "*.partial"));
            await using (var handed = await storage.OpenRangeAsync(id, VideoRendition.Fhd1080, 10, 19, default))
            {
                Assert.True(handed!.FromLocalCopy);
                Assert.Equal(converted[10..20], await All(handed.Content));
            }

            // converted again: the copy is replaced, whole
            var again = converted.Reverse().ToArray();
            await File.WriteAllBytesAsync(source, again);
            await storage.SaveRenditionAsync(id, VideoRendition.Hd720, source, default);
            Assert.Equal(again, await File.ReadAllBytesAsync(Path.Combine(folder, "720p.mp4")));

            // removed from the library: it leaves the bucket and the copy
            await storage.DeleteAsync(id, default);
            Assert.False(Directory.Exists(folder));
            Assert.Null(await storage.OpenRangeAsync(id, VideoRendition.Hd720, null, null, default));

            // a disk that would be left without its margin keeps the upload and skips the copy
            var noRoom = new R2PlatformCourseVideoStorage(minio.Client, Options(keep: true, margin: long.MaxValue / 2), TimeProvider.System);
            var crowded = Guid.NewGuid();
            await noRoom.SaveRenditionAsync(crowded, VideoRendition.Hd720, source, default);
            Assert.False(File.Exists(Path.Combine(copy, "videos", crowded.ToString("N"), "720p.mp4")));
            await using (var fromBucket = await noRoom.OpenRangeAsync(crowded, VideoRendition.Hd720, null, null, default))
            {
                Assert.False(fromBucket!.FromLocalCopy);
                Assert.Equal(again, await All(fromBucket.Content));
            }

            // without the setting the API only reads the copy: nothing is written
            var readOnly = new R2PlatformCourseVideoStorage(minio.Client, Options(keep: false), TimeProvider.System);
            var unkept = Guid.NewGuid();
            await readOnly.SaveRenditionAsync(unkept, VideoRendition.Hd720, source, default);
            Assert.False(Directory.Exists(Path.Combine(copy, "videos", unkept.ToString("N"))));
        }
        finally
        {
            File.Delete(source);
            if (Directory.Exists(copy))
            {
                Directory.Delete(copy, recursive: true);
            }
        }
    }

    [DockerFact]
    public async Task Tells_where_its_links_point()
    {
        await using var minio = await MinioFixture.StartAsync();
        var storage = CreateStorage(minio);

        var link = await storage.GetPlaybackUrlAsync(Guid.NewGuid(), VideoRendition.Hd720, TimeSpan.FromHours(2), default);

        // the browser checks this address before any video is opened: it has to be the one the links use
        Assert.Equal(link!.GetLeftPart(UriPartial.Authority), storage.PlaybackOrigin!.GetLeftPart(UriPartial.Authority));
    }

    private static async Task<byte[]> All(Stream stream)
    {
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static async Task<byte[]?> Read(R2PlatformCourseVideoStorage storage, Guid id, VideoRendition rendition)
    {
        await using var stream = await storage.OpenReadAsync(id, rendition, default);
        if (stream is null)
        {
            return null;
        }

        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static R2PlatformCourseVideoStorage CreateStorage(MinioFixture minio) =>
        new(minio.Client, minio.Options, TimeProvider.System);
}
