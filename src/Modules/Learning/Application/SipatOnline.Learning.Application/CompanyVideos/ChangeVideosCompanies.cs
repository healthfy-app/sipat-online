using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Gives many videos to some companies and takes them from others. With a company a video is private; with none it is everyone's again.</summary>
public sealed class ChangeVideosCompanies(CatalogAccess access, ICompanyDirectory companies, IVideoCompanyStore videos, AuditedChange changes)
    : IUseCase<ChangeVideosCompaniesCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeVideosCompaniesCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var asked = BulkVideoChange.Of(command.VideoIds, command.Add, command.Remove);
        if (!asked.IsSuccess) return asked.Error;
        if (!await companies.AllExistAsync(asked.Value.Add, cancellationToken)) return CompanyVideoErrors.CompanyNotListed;

        // who sees each video is what changes here: each one that did has a line, with the companies that came in and left
        var changed = await changes.RunAsync(
            async token => Result<IReadOnlyList<ChangedVideo>>.Success(await videos.ChangeAsync(asked.Value, token)),
            many => [.. many.Select(video =>
                access.Line("learning.platform_course.video_companies_changed", "platform_course_video", video.VideoId, video.Told()))],
            cancellationToken);
        return changed.AsDone();
    }
}
