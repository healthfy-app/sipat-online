using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The videos that are not for the company: the others', and its own when they are asked for too.</summary>
internal sealed class FakePrivateVideos(Guid others, Guid own) : IPrivateVideos
{
    /// <summary>How many times they were read.</summary>
    public int Reads { get; private set; }

    public Task<IReadOnlySet<Guid>> HiddenFromAsync(Guid companyId, bool withItsOwn, CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult<IReadOnlySet<Guid>>(withItsOwn ? new HashSet<Guid> { others, own } : new HashSet<Guid> { others });
    }

    public async Task<bool> IsHiddenFromAsync(Guid companyId, bool withItsOwn, Guid videoId, CancellationToken cancellationToken) =>
        (await HiddenFromAsync(companyId, withItsOwn, cancellationToken)).Contains(videoId);
}
