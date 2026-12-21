using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A YouTube or Vimeo link as a library item; the same link twice returns the first one.</summary>
public sealed class ExternalVideoRegistration(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IApplicationUnitOfWork unitOfWork)
{
    private const int MaximumTitleLength = 200;
    private const int MaximumExternalIdLength = ExternalVideoLink.MaximumIdLength;

    public async Task<Result<PlatformCourseVideo>> CreateAsync(
        string? provider,
        string? url,
        string? title,
        long? durationMilliseconds,
        CancellationToken cancellationToken, Guid? ownerTenantId = null)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, ownerTenantId);
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourseVideo>.Failure(permission.Error);
        }

        if (!Enum.TryParse<VideoProvider>(provider?.Trim(), true, out var parsedProvider)
            || parsedProvider == VideoProvider.Sipat
            || !Enum.IsDefined(parsedProvider))
        {
            return Failure<PlatformCourseVideo>(
                "learning.catalog.external_provider_invalid",
                "Escolha YouTube ou Vimeo.");
        }

        if (!ExternalVideoLink.TryParse(parsedProvider, url, out var externalId) || externalId.Length > MaximumExternalIdLength)
        {
            return Failure<PlatformCourseVideo>(
                "learning.catalog.external_link_invalid",
                "Não reconhecemos este link. Cole o endereço do vídeo no YouTube ou no Vimeo.");
        }

        var normalizedTitle = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > MaximumTitleLength)
        {
            return VideoTitleInvalid<PlatformCourseVideo>();
        }

        if (!Guid.TryParse(access.UserId, out var actorId))
        {
            return ActorRequired<PlatformCourseVideo>();
        }

        var existing = await catalogStore.FindExternalVideoAsync(parsedProvider, externalId, cancellationToken);
        if (existing is not null)
        {
            return Result<PlatformCourseVideo>.Success(existing);
        }

        var now = access.Now;
        var video = await catalogStore.AddExternalVideoAsync(
            parsedProvider,
            externalId,
            normalizedTitle,
            durationMilliseconds is > 0 ? durationMilliseconds.Value : 0,
            now, ownerTenantId,
            cancellationToken);

        // A concurrent request may have registered the same link first; only the creator audits it.
        if (video.CreatedAt == now)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
            await access.WriteAsync(
                actorId.ToString("D"), "learning.catalog.external_video_created", "platform_course_video", video.Id, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Result<PlatformCourseVideo>.Success(video);
    }
}
