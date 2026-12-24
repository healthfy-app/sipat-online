using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Infrastructure.Audiences;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>Who takes a company's trainings, and which of its days are live.</summary>
public sealed class DistributionPeople(PlatformDbContext db, TimeProvider clock) : IDistributionPeople
{
    /// <summary>The active people of the company who take trainings (all of them, or the ones given), with where each one is.</summary>
    public async Task<List<PlacedParticipant>> ActiveAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token)
    {
        var role = PlatformRoles.Participant.ToUpperInvariant();
        var people = db.Users.AsNoTracking()
            .OfCompany(tenantId).Where(user => user.IsActive && db.UserRoles.Any(link =>
                link.UserId == user.Id && db.Roles.Any(item => item.Id == link.RoleId && item.NormalizedName == role)));
        if (participantIds is not null)
        {
            var ids = participantIds.Distinct().ToArray();
            people = people.Where(user => ids.Contains(user.Id));
        }

        return await people.Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);
    }

    /// <summary>The days of the company's trainings that are published and not over yet (of all of them, or of one).</summary>
    public async Task<List<LiveTrack>> LiveTracksAsync(Guid tenantId, Guid? onlySipatId, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return await (
            from track in db.LearningTracks.AsNoTracking()
            join sipat in db.SipatEvents.AsNoTracking() on track.SipatEventId equals sipat.Id
            where track.TenantId == tenantId && sipat.TenantId == tenantId && sipat.Status == SipatEventStatus.Published && sipat.EndsAt > now
                && (onlySipatId == null || sipat.Id == onlySipatId)
            select new LiveTrack(track.Id, sipat.Id, sipat.Title)).ToListAsync(token);
    }

    public Task<IReadOnlyDictionary<Guid, TrainingAudience>> AudiencesAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token) =>
        EfTrainingAudiences.OfAsync(db, tenantId, sipatIds, token);
}
