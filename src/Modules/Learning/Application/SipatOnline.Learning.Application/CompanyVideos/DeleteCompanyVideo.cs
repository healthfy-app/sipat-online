using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>
/// Deletes one of the company's own videos. One still in a training, or already delivered to participants, stays: the
/// refusal says where it is.
/// </summary>
public sealed class DeleteCompanyVideo(
    ITenantContext tenant, ChangeableVideos videos, CatalogAccessGrant grant, IUseCase<DeleteVideoCommand, Done> delete)
    : IUseCase<DeleteCompanyVideoCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteCompanyVideoCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.CompanyRequired;
        var own = await videos.FindAsync(command.VideoId, company.Value, cancellationToken);
        if (!own.IsSuccess) return own.Error;
        grant.Grant(CatalogPermission.DeleteVideo, command.VideoId);
        return await delete.HandleAsync(new DeleteVideoCommand(command.VideoId), cancellationToken);
    }
}
