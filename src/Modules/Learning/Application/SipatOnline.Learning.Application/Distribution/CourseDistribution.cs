using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Gives a company's published training a course from the catalog; given before, only its extras follow.</summary>
public sealed class CourseDistribution(CompanyLearningAccess companies, IPlatformCourseCatalogStore catalog, ITrackExtras extras,
    TrackCreation creation, DistributionAudit audit, IApplicationUnitOfWork unitOfWork)
{
    public async Task<Result<Guid>> DistributeAsync(Guid tenantId, Guid sipatId, Guid courseId, CancellationToken token)
    {
        var access = await companies.GetAsync(tenantId, token);
        if (!access.IsSuccess) return Result<Guid>.Failure(access.Error);
        if (!access.Value.Events.Any(item => item.Id == sipatId))
            return DistributionErrors.Failure<Guid>("learning.sipat_not_found", "Escolha um treinamento publicado desta empresa.");
        var existing = access.Value.Courses.SingleOrDefault(item => item.SipatEventId == sipatId && item.SourceCourseId == courseId);
        var course = await catalog.FindCourseAsync(courseId, token);
        if (existing is not null)
        {
            // delivered before: only extras added or taken out since then reach it, and only when that is safe
            if (course is not null && course.Status == PlatformCourseStatus.Published && CourseSnapshots.HasHouseVideo(course.Videos))
            {
                await using var transaction = await unitOfWork.BeginTransactionAsync(token);
                if (await extras.MergeAsync(tenantId, existing.TrackId, course, token))
                {
                    await audit.WriteAsync(new AuditRecord(audit.UserId!, new TenantId(tenantId), "learning.course.extras_updated",
                        "learning_track", existing.TrackId.ToString("D"), audit.Now), token);
                    await transaction.CommitAsync(token);
                }
            }
            return Result<Guid>.Success(existing.TrackId);
        }
        // extras never count, so a course made only of extras would have nothing to complete
        if (course is null || course.Status != PlatformCourseStatus.Published || !CourseSnapshots.HasHouseVideo(course.Videos))
            return DistributionErrors.Failure<Guid>("learning.course_invalid", "Escolha um curso publicado com vídeos.");
        return await creation.CreateAsync(tenantId, sipatId, course, token);
    }
}
