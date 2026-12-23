using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The company's own videos, where each is used, and what it may still send.</summary>
public sealed class ListCompanyVideos(ITenantContext tenant, ICompanyPlans plans, ICompanyVideoReads videos, ICompanyVideoAccounts accounts)
    : IUseCase<ListCompanyVideosQuery, CompanyVideoLibrary>
{
    public async Task<Result<CompanyVideoLibrary>> HandleAsync(ListCompanyVideosQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.CompanyRequired;
        var own = await videos.ListAsync(company.Value, cancellationToken);
        var trainings = await videos.TrainingsWithAsync(company.Value, own.Select(video => video.Id).ToHashSet(), cancellationToken);
        var room = await accounts.RoomAsync(company.Value, except: null, cancellationToken);
        return Result<CompanyVideoLibrary>.Success(new CompanyVideoLibrary(
            own.Select(video => new CompanyVideo(video, trainings[video.Id].Distinct().ToArray())).ToArray(),
            own.Sum(video => video.SizeBytes),
            room.QuotaBytes,
            await accounts.HasAcceptedTermsAsync(company.Value, cancellationToken),
            (await plans.CapabilitiesAsync(cancellationToken)).InternalVideos));
    }
}
