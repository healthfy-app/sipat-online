using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The picture of a training: set, removed and read back.</summary>
public sealed class CourseCovers(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IApplicationUnitOfWork unitOfWork)
{
    public async Task<Result<PlatformCourse>> SetAsync(
        Guid courseId,
        string contentType,
        Stream content,
        long declaredSize,
        CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, courseId);
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        if (declaredSize is < 1 or > CoverImageRules.MaximumSizeBytes)
        {
            return CatalogErrors.CoverSizeInvalid;
        }

        var buffer = new byte[declaredSize];
        var read = 0;
        while (read < buffer.Length)
        {
            var count = await content.ReadAsync(buffer.AsMemory(read), cancellationToken);
            if (count == 0)
            {
                break;
            }

            read += count;
        }

        if (read != declaredSize ||
            await content.ReadAsync(new byte[1], cancellationToken) != 0 ||
            !CoverImageRules.HasSignature(buffer, contentType))
        {
            return CatalogErrors.CoverContentInvalid;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var saved = await catalogStore.SetCoverAsync(
            courseId, contentType, buffer, access.Now, cancellationToken);
        if (!saved)
        {
            return CatalogErrors.CourseNotFound;
        }

        await access.WriteAsync("learning.platform_course.cover_set", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var course = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        return course is null ? CatalogErrors.CourseNotFound : Result<PlatformCourse>.Success(course);
    }

    public async Task<Result<PlatformCourse>> RemoveAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, courseId);
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await catalogStore.RemoveCoverAsync(courseId, cancellationToken))
        {
            return CatalogErrors.CourseNotFound;
        }

        await access.WriteAsync("learning.platform_course.cover_removed", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var course = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        return course is null ? CatalogErrors.CourseNotFound : Result<PlatformCourse>.Success(course);
    }

    public async Task<Result<PlatformCourseCover>> GetAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourseCover>.Failure(permission.Error);
        }

        var cover = await catalogStore.GetCoverAsync(courseId, cancellationToken);
        return cover is null
            ? CatalogErrors.CoverNotFound
            : Result<PlatformCourseCover>.Success(cover);
    }
}
