using SipatOnline.Learning.Application.CompanyVideos.Uploads;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>Which company opened each upload, in memory.</summary>
internal sealed class FakeCompanyVideoUploads : ICompanyVideoUploadStore
{
    public Dictionary<Guid, Guid> Opened { get; } = [];

    public Task RecordAsync(Guid videoId, Guid companyId, DateTimeOffset startedAt, CancellationToken ct)
    {
        Opened[videoId] = companyId;
        return Task.CompletedTask;
    }

    public Task<bool> IsOfAsync(Guid videoId, Guid companyId, CancellationToken ct) =>
        Task.FromResult(Opened.TryGetValue(videoId, out var company) && company == companyId);

    public Task ForgetAsync(Guid videoId, CancellationToken ct)
    {
        Opened.Remove(videoId);
        return Task.CompletedTask;
    }
}
