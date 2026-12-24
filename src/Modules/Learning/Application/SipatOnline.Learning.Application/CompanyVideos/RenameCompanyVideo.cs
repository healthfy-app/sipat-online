using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Changes the name of one of the company's own videos.</summary>
public sealed class RenameCompanyVideo(ITenantContext tenant, IUseCase<RenameVideoCommand, Done> rename) : IUseCase<RenameCompanyVideoCommand, Done>
{
    public Task<Result<Done>> HandleAsync(RenameCompanyVideoCommand command, CancellationToken cancellationToken) =>
        tenant.Company().BindAsync(company => rename.HandleAsync(new RenameVideoCommand(command.VideoId, command.Title, company.Value), cancellationToken));
}
