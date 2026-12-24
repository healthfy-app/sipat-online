using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The file storage, or R2 without <c>DirectUpload</c>: every upload goes through the API's multipart form.</summary>
public sealed class NoDirectVideoUploadStore : IDirectVideoUploadStore, IChunkedVideoUploadStore
{
    public bool IsEnabled => false;

    public Task<DirectUploadTicket> CreateAsync(Guid videoId, string contentType, TimeSpan validFor, CancellationToken ct) =>
        throw Disabled();

    public Task<UploadedObject?> InspectAsync(Guid videoId, CancellationToken ct) => throw Disabled();

    public Task PromoteAsync(Guid videoId, string contentType, CancellationToken ct) => throw Disabled();

    public Task DeleteAsync(Guid videoId, CancellationToken ct) => throw Disabled();

    public Task<string> StartAsync(Guid videoId, string contentType, CancellationToken ct) => throw Disabled();

    public IReadOnlyList<SignedUploadPart> SignParts(Guid videoId, string uploadId, IReadOnlyList<int> partNumbers, TimeSpan validFor) =>
        throw Disabled();

    public Task<IReadOnlyList<StoredUploadPart>?> ListPartsAsync(Guid videoId, string uploadId, CancellationToken ct) => throw Disabled();

    public Task<bool> FinishAsync(Guid videoId, string uploadId, CancellationToken ct) => throw Disabled();

    public Task AbortAsync(Guid videoId, string uploadId, CancellationToken ct) => throw Disabled();

    private static InvalidOperationException Disabled() =>
        new("Direct video upload is disabled in this environment.");
}
