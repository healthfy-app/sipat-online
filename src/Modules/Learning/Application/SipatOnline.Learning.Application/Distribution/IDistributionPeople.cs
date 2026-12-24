using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Who takes a company's trainings, who each training is for, and which of its days are live.</summary>
public interface IDistributionPeople
{
    /// <summary>The active people of the company who take trainings (all of them, or the ones given), with where each one is.</summary>
    Task<List<PlacedParticipant>> ActiveAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token);

    /// <summary>The days of the company's trainings that are published and not over yet (of all of them, or of one).</summary>
    Task<List<LiveTrack>> LiveTracksAsync(Guid tenantId, Guid? onlySipatId, CancellationToken token);

    /// <summary>Who each of the trainings given is for.</summary>
    Task<IReadOnlyDictionary<Guid, TrainingAudience>> AudiencesAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token);
}
