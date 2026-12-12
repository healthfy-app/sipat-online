using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>Gives a company's published training a course from the catalog; given before, only its extras follow.</summary>
public sealed class CourseDistribution(CompanyLearningAccess companies, IPlatformCourseCatalogStore catalog, PlatformDbContext db,
    BonusLessonMerge bonus, TrackCreation creation, DistributionAudit audit)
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
                var track = await db.LearningTracks.SingleAsync(item => item.Id == existing.TrackId && item.TenantId == tenantId, token);
                if (track.CurrentRevisionId is Guid revisionId)
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(token);
                    if (await bonus.MergeAsync(track, revisionId, course, token))
                    {
                        await audit.WriteAsync(new AuditRecord(audit.UserId!, new TenantId(tenantId), "learning.course.extras_updated",
                            "learning_track", track.Id.ToString("D"), audit.Now), token);
                        await db.SaveChangesAsync(token);
                        await transaction.CommitAsync(token);
                    }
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
