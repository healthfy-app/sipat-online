namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days people of a company hold, and where those people are.</summary>
public interface IAssignedDays
{
    /// <summary>Where the people of the company are now (the ones given, or everyone), active or not.</summary>
    Task<IReadOnlyList<PlacedParticipant>> PlacesAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token);

    /// <summary>Who of <paramref name="participantIds"/> has progress on any of <paramref name="trackIds"/>.</summary>
    Task<IReadOnlyList<Guid>> StartedAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token);

    /// <summary>
    /// Deletes (not revokes) the days of <paramref name="trackIds"/> held by <paramref name="participantIds"/>, so someone
    /// who comes back gets them again; a day taken away on purpose stays as it is. How many went.
    /// </summary>
    Task<int> RemoveAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token);
}
