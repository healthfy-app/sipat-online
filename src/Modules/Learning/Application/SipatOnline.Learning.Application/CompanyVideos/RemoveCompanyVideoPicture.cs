using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Takes the picture off one of the company's own videos.</summary>
public sealed class RemoveCompanyVideoPicture(ITenantContext tenant, IUseCase<RemoveVideoPictureCommand, Done> remove)
    : IUseCase<RemoveCompanyVideoPictureCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveCompanyVideoPictureCommand command, CancellationToken cancellationToken) =>
        tenant.CurrentTenantId is { IsEmpty: false } company
            ? await remove.HandleAsync(new RemoveVideoPictureCommand(command.VideoId, company.Value), cancellationToken)
            : LearningErrors.TenantRequired;
}
