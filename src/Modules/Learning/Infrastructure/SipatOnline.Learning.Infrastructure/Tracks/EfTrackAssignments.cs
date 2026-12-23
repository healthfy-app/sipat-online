using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Domain.Assignments;

namespace SipatOnline.Learning.Infrastructure.Tracks;

public sealed class EfTrackAssignments(PlatformDbContext db, UserManager<PlatformIdentityUser> users) : ITrackAssignments
{
    public async Task<bool> IsActiveParticipantAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().OfCompany(tenantId.Value)
            .SingleOrDefaultAsync(user => user.Id == participantId && user.IsActive, cancellationToken) is { } person &&
        await users.IsInRoleAsync(person, PlatformRoles.Participant);

    public Task<bool> IsAssignedAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken) =>
        db.LearningAssignments.AsNoTracking().OfCompany(tenantId.Value).AnyAsync(
            assignment => assignment.ParticipantId == participantId && assignment.TrackId == trackId && assignment.RevokedAt == null, cancellationToken);

    public void Add(LearningAssignment assignment) => db.LearningAssignments.Add(TrackRows.ToEntity(assignment));
}
