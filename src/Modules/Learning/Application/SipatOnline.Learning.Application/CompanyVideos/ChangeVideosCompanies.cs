using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Gives many videos to some companies and takes them from others. With a company a video is private; with none it is everyone's again.</summary>
public sealed class ChangeVideosCompanies(CatalogAccess access, ICompanyDirectory companies, IVideoCompanyStore videos, AuditedChange changes)
    : IUseCase<ChangeVideosCompaniesCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeVideosCompaniesCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!await companies.AllExistAsync(command.Change.Add, cancellationToken)) return CompanyVideoErrors.CompanyNotListed;
        return await changes.RunAsync(
            async token =>
            {
                await videos.ChangeAsync(command.Change, token);
                return Done.Success;
            },
            _ => access.Line("learning.platform_course.video_companies_changed", "platform_course_video", command.Change.VideoIds, "videos"),
            cancellationToken);
    }
}
