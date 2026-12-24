using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Infrastructure.Audiences;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>Who takes a company's trainings, and which of its days are live.</summary>
public sealed class DistributionPeople(PlatformDbContext db, TimeProvider clock) : IDistributionPeople
{
    /// <summary>The active people of the company who take trainings, with where each one is.</summary>
    public Task<List<PlacedParticipant>> ActiveAsync(Guid tenantId, CancellationToken token) =>
        db.People(tenantId).AsNoTracking().Where(user => user.IsActive)
            .Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);

    /// <summary>The days of the company's trainings that are published and not over yet (of all of them, or of one).</summary>
    public Task<List<LiveTrack>> LiveTracksAsync(Guid tenantId, Guid? onlySipatId, CancellationToken token) => (
            from track in db.LearningTracks.AsNoTracking().OfCompany(tenantId)
            join sipat in db.LiveTrainingsOf(tenantId, onlySipatId, clock.GetUtcNow()) on track.SipatEventId equals sipat.Id
            select new LiveTrack(track.Id, sipat.Id, sipat.Title)).ToListAsync(token);

    public Task<IReadOnlyDictionary<Guid, TrainingAudience>> AudiencesAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token) =>
        EfTrainingAudiences.OfAsync(db, tenantId, sipatIds, token);
}
