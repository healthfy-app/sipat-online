using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Learning.Videos;

public sealed class FilePlatformCourseVideoStorageTests
{
    [Fact]
    public async Task Keeps_both_renditions_apart()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"sipat-file-storage-{Guid.NewGuid():N}");
        try
        {
            var storage = new FilePlatformCourseVideoStorage(directory, isDevelopment: false);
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

            Assert.True(File.Exists(Path.Combine(directory, $"{id:N}.video")));
            Assert.True(File.Exists(Path.Combine(directory, $"{id:N}.480p.video")));
            Assert.Equal(new byte[] { 1, 1, 1, 1, 1 }, await Read(storage, id, VideoRendition.Hd720));
            Assert.Equal(new byte[] { 2, 2, 2 }, await Read(storage, id, VideoRendition.Sd480));
            Assert.Null(await storage.GetPlaybackUrlAsync(id, VideoRendition.Sd480, TimeSpan.FromHours(1), default));

            await storage.DeleteAsync(id, default);
            Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Hd720, default));
            Assert.Null(await storage.OpenReadAsync(id, VideoRendition.Sd480, default));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Replaces_a_rendition_while_it_is_being_read()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"sipat-file-storage-{Guid.NewGuid():N}");
        var source = Path.Combine(Path.GetTempPath(), $"sipat-new-{Guid.NewGuid():N}.mp4");
        try
        {
            var storage = new FilePlatformCourseVideoStorage(directory, isDevelopment: false);
            var id = Guid.NewGuid();
            Directory.CreateDirectory(directory);
            var oldBytes = Enumerable.Repeat((byte)7, 100_000).ToArray();
            await File.WriteAllBytesAsync(Path.Combine(directory, $"{id:N}.video"), oldBytes);
            await File.WriteAllBytesAsync(source, [9, 9, 9]);

            await using (var reading = await storage.OpenReadAsync(id, VideoRendition.Hd720, default))
            {
                Assert.NotNull(reading);
                var first = new byte[10];
                await reading!.ReadExactlyAsync(first);

                await storage.SaveRenditionAsync(id, VideoRendition.Hd720, source, default);

                using var rest = new MemoryStream();
                await reading.CopyToAsync(rest);
                Assert.Equal(oldBytes.Length - 10, rest.Length);
                Assert.All(rest.ToArray(), value => Assert.Equal(7, value));
            }

            Assert.Equal(new byte[] { 9, 9, 9 }, await Read(storage, id, VideoRendition.Hd720));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            File.Delete(source);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Reads_only_the_stretch_asked_for()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"sipat-file-storage-{Guid.NewGuid():N}");
        var source = Path.Combine(Path.GetTempPath(), $"sipat-stretch-{Guid.NewGuid():N}.mp4");
        var bytes = Enumerable.Range(0, 1000).Select(index => (byte)(index % 251)).ToArray();
        try
        {
            var storage = new FilePlatformCourseVideoStorage(directory, isDevelopment: false);
            var id = Guid.NewGuid();
            await File.WriteAllBytesAsync(source, bytes);
            await storage.SaveRenditionAsync(id, VideoRendition.Hd720, source, default);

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

            await using (var onwards = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 900, null, default))
            {
                Assert.Equal((900L, 999L, 1000L), (onwards!.From, onwards.To, onwards.TotalLength));
                Assert.Equal(bytes[900..], await All(onwards.Content));
            }

            // an end beyond the file is trimmed to it
            await using (var trimmed = await storage.OpenRangeAsync(id, VideoRendition.Hd720, 100, 5000, default))
            {
                Assert.Equal((100L, 999L, 1000L), (trimmed!.From, trimmed.To, trimmed.TotalLength));
                Assert.Equal(bytes[100..], await All(trimmed.Content));
            }

            var beyond = await Assert.ThrowsAsync<VideoRangeNotSatisfiableException>(
                () => storage.OpenRangeAsync(id, VideoRendition.Hd720, 1000, null, default));
            Assert.Equal(1000, beyond.TotalLength);

            Assert.Null(await storage.OpenRangeAsync(Guid.NewGuid(), VideoRendition.Hd720, 0, null, default));
            Assert.Null(await storage.OpenRangeAsync(id, VideoRendition.Sd480, null, null, default));
            Assert.Null(storage.PlaybackOrigin);

            // the file is free again once each stretch is closed
            await storage.DeleteAsync(id, default);
            Assert.Null(await storage.OpenRangeAsync(id, VideoRendition.Hd720, null, null, default));
        }
        finally
        {
            File.Delete(source);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task An_upload_takes_its_name_only_when_it_is_the_video_it_says_it_is()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"sipat-file-storage-{Guid.NewGuid():N}");
        byte[] video = [0, 0, 0, 24, .. "ftypisom"u8, 1, 2, 3, 4];
        try
        {
            var storage = new FilePlatformCourseVideoStorage(directory, isDevelopment: false);
            var id = Guid.NewGuid();

            Assert.Equal(VideoErrors.TypeInvalid, (await storage.SaveAsync(id, new MemoryStream(video), "image/png", video.Length, default)).Error);
            Assert.Equal(VideoErrors.SizeInvalid, (await storage.SaveAsync(id, new MemoryStream(video), "video/mp4", 0, default)).Error);
            // shorter than declared, and another format under the name of an mp4
            Assert.Equal(VideoErrors.ContentInvalid, (await storage.SaveAsync(id, new MemoryStream(video), "video/mp4", video.Length + 1, default)).Error);
            Assert.Equal(VideoErrors.ContentInvalid, (await storage.SaveAsync(id, new MemoryStream(video), "video/webm", video.Length, default)).Error);
            Assert.Empty(Directory.GetFiles(directory));

            var saved = await storage.SaveAsync(id, new MemoryStream(video), "video/mp4", video.Length, default);
            Assert.Equal(("video/mp4", (long)video.Length), (saved.Value.ContentType, saved.Value.SizeBytes));
            Assert.Equal(video, await Read(storage, id, VideoRendition.Hd720));

            // the video already there is not written over, and what was sent is not left behind
            await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(id, new MemoryStream(video), "video/mp4", video.Length, default));
            Assert.Single(Directory.GetFiles(directory));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static async Task<byte[]> All(Stream stream)
    {
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static async Task<byte[]?> Read(FilePlatformCourseVideoStorage storage, Guid id, VideoRendition rendition)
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
}
