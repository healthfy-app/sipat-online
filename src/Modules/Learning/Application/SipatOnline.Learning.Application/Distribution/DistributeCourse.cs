using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Gives a company's published training a course from the catalog, and answers with the track made of it; given before, only
/// its extras follow.
/// </summary>
public sealed class DistributeCourse(CompanyLearningAccess companies, IPlatformCourseCatalogStore catalog, ITrackExtras extras,
    TrackCreation creation, DistributionAudit audit, IApplicationUnitOfWork unitOfWork) : IUseCase<DistributeCourseCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DistributeCourseCommand command, CancellationToken cancellationToken)
    {
        var (companyId, sipatId, courseId) = command;
        var access = await companies.GetAsync(companyId, cancellationToken);
        if (!access.IsSuccess) return access.Error;
        if (!access.Value.Events.Any(item => item.Id == sipatId)) return DistributionErrors.TrainingNotPublished;

        var course = await catalog.FindCourseAsync(courseId, cancellationToken);
        // extras never count, so a course made only of extras would have nothing to complete
        var deliverable = course is not null && course.Status == PlatformCourseStatus.Published && CourseSnapshots.HasHouseVideo(course.Videos);
        if (access.Value.Courses.SingleOrDefault(item => item.SipatEventId == sipatId && item.SourceCourseId == courseId) is { } existing)
        {
            if (deliverable) await FollowExtrasAsync(companyId, existing.TrackId, course!, cancellationToken);
            return Result<Guid>.Success(existing.TrackId);
        }

        return deliverable
            ? await creation.CreateAsync(companyId, sipatId, course!, cancellationToken)
            : DistributionErrors.CourseInvalid;
    }

    /// <summary>Delivered before: only the extras added or taken out since then reach it, and only when that is safe.</summary>
    private async Task FollowExtrasAsync(Guid companyId, Guid trackId, PlatformCourse course, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await extras.MergeAsync(companyId, trackId, course, cancellationToken)) return;
        await audit.WriteAsync(new AuditRecord(audit.UserId!, new TenantId(companyId), "learning.course.extras_updated",
            "learning_track", trackId.ToString("D"), audit.Now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
