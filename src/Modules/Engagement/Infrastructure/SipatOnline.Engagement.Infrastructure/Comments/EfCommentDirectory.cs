using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Learning.Application;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The account, the video, the trainings and the company, as the comments read them. Other companies' rows are kept out by the global filter.</summary>
public sealed class EfCommentDirectory(PlatformDbContext db, TimeProvider clock) : ICommentDirectory
{
    public async Task<CommentMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken)
    {
        // the comments are of a plan: in a company whose plan has none they are off, whatever its switch says
        var inPlan = (int)PlanFeatures.From(PlanFeature.Comments);
        var found = await db.Users.AsNoTracking().Where(item => item.Id == user).Select(item => new
        {
            item.DisplayName,
            item.IsActive,
            item.TenantId,
            Picture = db.UserPictures.Where(picture => picture.UserId == item.Id).Select(picture => picture.Version).FirstOrDefault(),
            Muted = db.ChatMutes.Any(mute => mute.UserId == item.Id),
            Enabled = db.Tenants.Any(company => company.Id == tenant && company.IsActive && !company.CommentsDisabled && company.Plan >= inPlan)
        }).SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new CommentMember(found.DisplayName, found.Picture is null ? null : UserPictureEntity.Link(user, found.Picture),
            found.IsActive, found.TenantId, found.Muted, found.Enabled);
    }

    public async Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var today = DayOpening.Today(clock);
        return await (from assignment in db.LearningAssignments.AsNoTracking()
                      join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                      join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                      where assignment.ParticipantId == viewer.User && assignment.TrackId == trackId && assignment.RevokedAt == null &&
                          lesson.TrackId == trackId && lesson.Id == lessonId && (track.OpensOn == null || track.OpensOn <= today)
                      select new CommentPlace(track.SipatEventId, lesson.ProviderAssetReference, lesson.Title)).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken cancellationToken) =>
        db.LearningAssignments.AsNoTracking().AnyAsync(assignment => assignment.ParticipantId == viewer.User && assignment.RevokedAt == null &&
            db.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == trainingId), cancellationToken);

    public Task<bool> MayModerateAsync(CommentViewer viewer, Guid user, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, viewer.Tenant, viewer.Reach, user, cancellationToken);

    public Task<bool> SwitchedOffAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => item.CommentsDisabled).SingleAsync(cancellationToken);

    public async Task SwitchAsync(Guid tenant, bool off, CancellationToken cancellationToken) =>
        (await db.Tenants.SingleAsync(item => item.Id == tenant, cancellationToken)).CommentsDisabled = off;
}
