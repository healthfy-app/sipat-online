using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Who leaves the audience of a training: was in it, and is not any more.</summary>
public static class AudienceLeaving
{
    /// <summary>
    /// People who changed unit or sector: each training they were in where they were, and are not in where they are now.
    /// Someone no longer in the company (not in <paramref name="current"/>) is left alone.
    /// </summary>
    public static (Guid ParticipantId, Guid SipatId)[] AfterMoves(
        IEnumerable<(Guid ParticipantId, Guid? UnitId, Guid? SectorId)> before,
        IReadOnlyDictionary<Guid, PlacedParticipant> current,
        IReadOnlyDictionary<Guid, TrainingAudience> audiences) => (
            from person in before
            where current.ContainsKey(person.ParticipantId)
            from audience in audiences
            where audience.Value.Includes(person.UnitId, person.SectorId) &&
                !audience.Value.Includes(current[person.ParticipantId].UnitId, current[person.ParticipantId].SectorId)
            select (person.ParticipantId, audience.Key)).ToArray();

    /// <summary>A training changed who it is for: the people it included before and does not include now.</summary>
    public static (Guid ParticipantId, Guid SipatId)[] AfterAudienceChange(
        IEnumerable<PlacedParticipant> people, Guid sipatId, TrainingAudience before, TrainingAudience after) =>
        people
            .Where(person => before.Includes(person.UnitId, person.SectorId) && !after.Includes(person.UnitId, person.SectorId))
            .Select(person => (person.Id, sipatId)).ToArray();
}
