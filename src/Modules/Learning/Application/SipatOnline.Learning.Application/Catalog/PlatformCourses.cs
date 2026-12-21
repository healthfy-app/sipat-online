using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The operation's trainings (themes): list, create, change the details, duplicate and delete.</summary>
public sealed class PlatformCourses(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IApplicationUnitOfWork unitOfWork)
{
    public const int MaximumTitleLength = 200;
    private const int MaximumDescriptionLength = 2000;

    public async Task<Result<IReadOnlyList<PlatformCourse>>> ListAsync(
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        return permission.IsSuccess
            ? Result<IReadOnlyList<PlatformCourse>>.Success(
                await catalogStore.ListAsync(cancellationToken))
            : Result<IReadOnlyList<PlatformCourse>>.Failure(permission.Error);
    }

    public async Task<Result<PlatformCourse>> CreateAsync(
        string? title,
        string? description,
        bool gamificationEnabled,
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        var details = ValidateDetails(title, description);
        if (!details.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(details.Error);
        }

        if (string.IsNullOrWhiteSpace(access.UserId))
        {
            return ActorRequired<PlatformCourse>();
        }

        var course = new PlatformCourse(
            Guid.NewGuid(),
            details.Value.Title,
            details.Value.Description,
            access.Now,
            PlatformCourseStatus.Draft,
            gamificationEnabled,
            [],
            []);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var addResult = await catalogStore.AddCourseAsync(course, cancellationToken);
        if (!addResult.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(addResult.Error);
        }

        await access.WriteAsync("learning.platform_course.created", "platform_course", course.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformCourse>.Success(course);
    }

    public async Task<Result<PlatformCourse>> UpdateAsync(
        Guid courseId,
        string? title,
        string? description,
        PlatformCourseStatus status,
        bool gamificationEnabled,
        GamificationGameType? gameType,
        CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, courseId);
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        var details = ValidateDetails(title, description);
        if (!details.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(details.Error);
        }

        var course = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CourseNotFound<PlatformCourse>();
        }

        if (!Enum.IsDefined(status))
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.status_invalid",
                "O status do curso é inválido.");
        }

        if (gameType is { } requestedType && !Enum.IsDefined(requestedType))
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.game_type_invalid",
                "O tipo de jogo informado é inválido.");
        }

        var resolvedGameType = gameType ?? course.GameType;
        if (status == PlatformCourseStatus.Published && course.Videos.Count == 0)
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.publish_requires_video",
                "Vincule ao menos um vídeo antes de publicar o curso.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var updated = await catalogStore.UpdateCourseAsync(
            courseId,
            details.Value.Title,
            details.Value.Description,
            status,
            gamificationEnabled,
            resolvedGameType,
            cancellationToken);
        if (!updated)
        {
            return CourseNotFound<PlatformCourse>();
        }

        await access.WriteAsync("learning.platform_course.updated", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformCourse>.Success(course with
        {
            Title = details.Value.Title,
            Description = details.Value.Description,
            Status = status,
            GamificationEnabled = gamificationEnabled,
            GameType = resolvedGameType
        });
    }

    public async Task<Result<PlatformCourse>> DuplicateAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        var source = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        if (source is null)
        {
            return CourseNotFound<PlatformCourse>();
        }

        var suffix = " (cópia)";
        var title = source.Title.Length + suffix.Length > MaximumTitleLength
            ? source.Title[..(MaximumTitleLength - suffix.Length)] + suffix
            : source.Title + suffix;
        var copy = source with
        {
            Id = Guid.NewGuid(),
            Title = title,
            CreatedAt = access.Now,
            Status = PlatformCourseStatus.Draft
        };

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await catalogStore.DuplicateCourseAsync(courseId, copy, cancellationToken);
        await access.WriteAsync("learning.platform_course.duplicated", "platform_course", copy.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformCourse>.Success(await catalogStore.FindCourseAsync(copy.Id, cancellationToken) ?? copy);
    }

    /// <summary>Deletes a theme. Companies that already received it keep their copy.</summary>
    public async Task<Result<bool>> DeleteAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return permission;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await catalogStore.DeleteCourseAsync(courseId, cancellationToken))
        {
            return CourseNotFound<bool>();
        }

        await access.WriteAsync("learning.platform_course.deleted", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private static Result<(string Title, string? Description)> ValidateDetails(
        string? title,
        string? description)
    {
        var normalizedTitle = title?.Trim();
        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > MaximumTitleLength)
        {
            return Failure<(string Title, string? Description)>(
                "learning.platform_course.title_invalid",
                "O título do curso deve ter entre 1 e 200 caracteres.");
        }

        return normalizedDescription is { Length: > MaximumDescriptionLength }
            ? Failure<(string Title, string? Description)>(
                "learning.platform_course.description_invalid",
                "A descrição deve ter no máximo 2.000 caracteres.")
            : Result<(string Title, string? Description)>.Success((normalizedTitle, normalizedDescription));
    }
}
