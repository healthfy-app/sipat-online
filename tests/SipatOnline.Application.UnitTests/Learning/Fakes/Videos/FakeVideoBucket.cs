using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The bucket the browser sends to: what arrived in it, and the parts of an upload still going.</summary>
internal sealed class FakeVideoBucket(List<string> journal) : IDirectVideoUploadStore, IChunkedVideoUploadStore
{
    /// <summary>The first bytes of an MP4.</summary>
    public static readonly byte[] Mp4 = [0, 0, 0, 24, .. "ftypmp42"u8];

    public bool IsEnabled { get; init; } = true;

    /// <summary>What is there, whatever the video; none when nothing arrived.</summary>
    public UploadedObject? Arrived { get; set; }

    /// <summary>The parts of the upload; none when the bucket no longer has it.</summary>
    public IReadOnlyList<StoredUploadPart>? Parts { get; init; }

    public TimeSpan? LinkLasts { get; private set; }

    public IReadOnlyList<int>? Signed { get; private set; }

    public Task<DirectUploadTicket> CreateAsync(Guid videoId, string contentType, TimeSpan validFor, CancellationToken ct)
    {
        LinkLasts = validFor;
        return Task.FromResult(new DirectUploadTicket(videoId, new Uri("https://bucket.example/put"), contentType, DateTimeOffset.UnixEpoch));
    }

    public Task<UploadedObject?> InspectAsync(Guid videoId, CancellationToken ct) => Task.FromResult(Arrived);

    /// <summary>Another complete of the same video already moved what arrived.</summary>
    public bool AlreadyMoved { get; init; }

    public Task PromoteAsync(Guid videoId, string contentType, CancellationToken ct)
    {
        if (AlreadyMoved) throw new InvalidOperationException("Not there.");
        journal.Add("bucket:promote");
        return Task.CompletedTask;
    }

    /// <summary>The next deletion finds the bucket not answering; the one after it goes through.</summary>
    public bool DeleteFails { get; set; }

    public Task DeleteAsync(Guid videoId, CancellationToken ct)
    {
        if (DeleteFails)
        {
            DeleteFails = false;
            throw new IOException("The bucket did not answer.");
        }

        Arrived = null;
        journal.Add("bucket:delete");
        return Task.CompletedTask;
    }

    public Task<string> StartAsync(Guid videoId, string contentType, CancellationToken ct)
    {
        journal.Add("bucket:start");
        return Task.FromResult("upload-1");
    }

    public IReadOnlyList<SignedUploadPart> SignParts(Guid videoId, string uploadId, IReadOnlyList<int> partNumbers, TimeSpan validFor)
    {
        (Signed, LinkLasts) = (partNumbers, validFor);
        return partNumbers.Select(number => new SignedUploadPart(number, new Uri($"https://bucket.example/{number}"))).ToArray();
    }

    public Task<IReadOnlyList<StoredUploadPart>?> ListPartsAsync(Guid videoId, string uploadId, CancellationToken ct) => Task.FromResult(Parts);

    public Task<bool> FinishAsync(Guid videoId, string uploadId, CancellationToken ct) => Task.FromResult(Parts is not null);

    public Task AbortAsync(Guid videoId, string uploadId, CancellationToken ct)
    {
        journal.Add("bucket:abort");
        return Task.CompletedTask;
    }
}
