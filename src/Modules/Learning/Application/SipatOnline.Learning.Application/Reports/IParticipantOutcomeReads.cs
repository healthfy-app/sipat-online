namespace SipatOnline.Learning.Application.Reports;

/// <summary>Reads what a person made of the games, and their certificates.</summary>
public interface IParticipantOutcomeReads
{
    /// <param name="trainings">Only the games of these trainings count; null is every one. The certificates go with the person.</param>
    Task<ParticipantOutcomes> ReadAsync(Guid tenantId, Guid participantId, IReadOnlySet<Guid>? trainings, CancellationToken token);
}
