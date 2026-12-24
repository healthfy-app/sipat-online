using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Mutes;

namespace SipatOnline.Engagement.Application.Mutes;

/// <summary>Who of a company is silenced: reads, and writes neither comments nor in the chat. One list for both.</summary>
public interface IMuteList
{
    /// <summary>Whether the person is of the company and within the reach of who moderates.</summary>
    Task<bool> ReachesAsync(Guid tenant, CompanyReach reach, Guid person, CancellationToken cancellationToken);

    /// <summary>Silences or lets write again. False when it already was so, even at this very moment.</summary>
    Task<bool> SetAsync(MuteOrder order, DateTimeOffset now, CancellationToken cancellationToken);
}
