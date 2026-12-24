using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <summary>Gives a training its picture.</summary>
public sealed class SetCourseCover(CatalogAccess access, ICourseCoverStore covers, CourseChanges changes) : IUseCase<SetCourseCoverCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetCourseCoverCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        if (command.File is not { } file) return CatalogErrors.CoverMissing;
        var cover = await ReadAsync(file, cancellationToken);
        if (!cover.IsSuccess) return cover.Error;

        return await changes.RunAsync(command.CourseId, "learning.platform_course.cover_set",
            async (course, token) => await covers.SetAsync(course.Id, cover.Value, access.Now, token) ? Result<bool>.Success(true) : CatalogErrors.CourseNotFound,
            cancellationToken);
    }

    /// <summary>The picture, when it is exactly as large as was said and starts like a file of its type.</summary>
    private static async Task<Result<PlatformCourseCover>> ReadAsync(CoverFile file, CancellationToken cancellationToken)
    {
        if (!CoverImageRules.IsSizeValid(file.SizeBytes)) return CatalogErrors.CoverSizeInvalid;
        var data = new byte[file.SizeBytes];
        var read = await file.Content.ReadAtLeastAsync(data, data.Length, throwOnEndOfStream: false, cancellationToken);
        var whole = read == data.Length && await file.Content.ReadAsync(new byte[1], cancellationToken) == 0;
        return whole && CoverImageRules.HasSignature(data, file.ContentType)
            ? Result<PlatformCourseCover>.Success(new PlatformCourseCover(file.ContentType, data))
            : CatalogErrors.CoverContentInvalid;
    }
}
