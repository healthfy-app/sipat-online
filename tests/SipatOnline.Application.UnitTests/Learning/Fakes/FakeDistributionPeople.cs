using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The people of a company who take trainings, who each training is for, and the days that are live.</summary>
internal sealed class FakeDistributionPeople : IDistributionPeople
{
    public List<PlacedParticipant> People { get; } = [];

    public List<LiveTrack> Live { get; } = [];

    /// <summary>A training that is not here is for the whole company.</summary>
    public Dictionary<Guid, TrainingAudience> Audiences { get; } = [];

    public Task<List<PlacedParticipant>> ActiveAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token) =>
        Task.FromResult(People.Where(person => participantIds is null || participantIds.Contains(person.Id)).ToList());

    public Task<List<LiveTrack>> LiveTracksAsync(Guid tenantId, Guid? onlySipatId, CancellationToken token) =>
        Task.FromResult(Live.Where(track => onlySipatId is null || track.SipatId == onlySipatId).ToList());

    public Task<IReadOnlyDictionary<Guid, TrainingAudience>> AudiencesAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token) =>
        Task.FromResult<IReadOnlyDictionary<Guid, TrainingAudience>>(
            sipatIds.ToDictionary(id => id, id => Audiences.GetValueOrDefault(id, TrainingAudience.Everyone)));
}
