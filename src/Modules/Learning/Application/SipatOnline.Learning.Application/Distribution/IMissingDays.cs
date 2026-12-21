namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The live days that active participants should have and do not, given in one go.</summary>
public interface IMissingDays
{
    /// <summary>
    /// Gives the people given (or everyone) each day of a live training for them that they lack (a day taken away on
    /// purpose counts as had); returns the days written.
    /// </summary>
    Task<IReadOnlyList<LiveTrack>> GiveAsync(
        Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId, CancellationToken token);
}
