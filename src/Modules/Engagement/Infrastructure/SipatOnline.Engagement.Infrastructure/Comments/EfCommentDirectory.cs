using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Observation;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The account, the video, the trainings and the company, as the comments read them. Other companies' rows are kept out by the global filter.</summary>
public sealed class EfCommentDirectory(PlatformDbContext db, TimeProvider clock) : ICommentDirectory, IOpenVideos
{
    public async Task<CommentMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken)
    {
        var found = await (from account in db.Users.AsNoTracking().Where(item => item.Id == user)
                           from company in db.Tenants.AsNoTracking().Where(item => item.Id == tenant).DefaultIfEmpty()
                           select new
                           {
                               account.DisplayName,
                               account.IsActive,
                               account.TenantId,
                               Picture = db.UserPictures.Where(picture => picture.UserId == account.Id).Select(picture => picture.Version).FirstOrDefault(),
                               Muted = db.ChatMutes.Any(mute => mute.UserId == account.Id),
                               SwitchedOn = company != null && company.IsActive && !company.CommentsDisabled,
                               Plan = company == null ? 0 : company.Plan
                           }).SingleOrDefaultAsync(cancellationToken);
        // the comments are of a plan: in a company whose plan has none they are off, whatever its switch says
        return found is null ? null : new CommentMember(found.DisplayName, ProfilePictureAddress.Of(user, found.Picture),
            found.IsActive, found.TenantId, found.Muted, found.SwitchedOn && CompanyCapabilities.Of(found.Plan).Comments);
    }

    public Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken cancellationToken) =>
        OpenVideoAsync(db.LearningTracks.Where(track => db.LearningAssignments.Any(assignment =>
            assignment.TrackId == track.Id && assignment.ParticipantId == viewer.User && assignment.RevokedAt == null)), trackId, lessonId, cancellationToken);

    public Task<CommentPlace?> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken) =>
        OpenVideoAsync(db.LearningTracks, trackId, lessonId, cancellationToken);

    public Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken cancellationToken) =>
        db.LearningAssignments.AsNoTracking().AnyAsync(assignment => assignment.ParticipantId == viewer.User && assignment.RevokedAt == null &&
            db.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == trainingId), cancellationToken);

    public Task<DateTimeOffset?> TrainingEndAsync(Guid trainingId, CancellationToken cancellationToken) =>
        db.SipatEvents.AsNoTracking().Where(training => training.Id == trainingId).Select(training => (DateTimeOffset?)training.EndsAt).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> SwitchAsync(Guid tenant, bool off, CancellationToken cancellationToken) =>
        await db.Tenants.Where(item => item.Id == tenant && item.CommentsDisabled != off)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.CommentsDisabled, off), cancellationToken) > 0;

    /// <summary>The video, when its day is one of <paramref name="days"/> and has opened.</summary>
    private Task<CommentPlace?> OpenVideoAsync(IQueryable<LearningTrackEntity> days, Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var today = Brasilia.Today(clock);
        return (from track in days.AsNoTracking()
                join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                where track.Id == trackId && lesson.TrackId == trackId && lesson.Id == lessonId && (track.OpensOn == null || track.OpensOn <= today)
                select new CommentPlace(track.SipatEventId, lesson.ProviderAssetReference, lesson.Title)).FirstOrDefaultAsync(cancellationToken);
    }
}
