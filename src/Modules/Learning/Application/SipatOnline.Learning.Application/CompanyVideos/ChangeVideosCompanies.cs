using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Gives many videos to some companies and takes them from others. With a company a video is private; with none it is everyone's again.</summary>
public sealed class ChangeVideosCompanies(CatalogAccess access, ICompanyDirectory companies, IVideoCompanyStore videos)
    : IUseCase<ChangeVideosCompaniesCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeVideosCompaniesCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!await companies.AllExistAsync(command.Change.Add, cancellationToken)) return CompanyVideoErrors.CompanyNotListed;
        await videos.ChangeAsync(command.Change, cancellationToken);
        return Done.Success;
    }
}
