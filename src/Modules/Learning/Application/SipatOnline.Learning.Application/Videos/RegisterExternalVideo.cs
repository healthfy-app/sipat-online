using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>A YouTube or Vimeo link as a library item; the same link twice returns the first one.</summary>
public sealed class RegisterExternalVideo(
    CatalogAccess access, IVideoLibraryReads library, IVideoLibraryStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<RegisterExternalVideoCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(RegisterExternalVideoCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, command.OwnerId);
        if (!permission.IsSuccess) return permission.Error;
        if (ProviderOf(command.Provider) is not { } provider) return VideoErrors.ExternalProviderInvalid;
        if (!ExternalVideoLink.TryParse(provider, command.Url, out var externalId) || externalId.Length > ExternalVideoLink.MaximumIdLength)
            return VideoErrors.ExternalLinkInvalid;
        if (VideoTitle.Of(command.Title) is not { } title) return VideoErrors.TitleInvalid;
        if (!Guid.TryParse(access.UserId, out var actorId)) return CatalogErrors.ActorRequired;
        if (await library.FindExternalAsync(provider, externalId, cancellationToken) is { } existing)
            return Result<PlatformCourseVideo>.Success(existing);

        var asked = new PlatformCourseVideo(
            Guid.NewGuid(), title, "external", SizeBytes: 0, command.DurationMilliseconds is > 0 ? command.DurationMilliseconds.Value : 0, access.Now, [],
            Provider: provider, ExternalId: externalId, OwnerTenantId: command.OwnerId);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var video = await store.AddExternalAsync(asked, cancellationToken);
        // another request may have registered the same link first: only what this one put in the library has a line
        if (video.Id == asked.Id)
        {
            await access.WriteAsync(
                actorId.ToString("D"), "learning.catalog.external_video_created", "platform_course_video", video.Id, asked.CreatedAt, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformCourseVideo>.Success(video);
    }

    private static VideoProvider? ProviderOf(string? name) =>
        Enum.TryParse<VideoProvider>(name?.Trim(), true, out var provider) && Enum.IsDefined(provider) && provider != VideoProvider.Sipat
            ? provider : null;
}
