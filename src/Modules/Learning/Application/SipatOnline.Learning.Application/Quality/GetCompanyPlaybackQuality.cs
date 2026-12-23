using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The operation's video quality page of one company.</summary>
public sealed class GetCompanyPlaybackQuality(CompanyQualityReading reading) : IUseCase<CompanyPlaybackQualityQuery, CompanyPlaybackQuality>
{
    public Task<Result<CompanyPlaybackQuality>> HandleAsync(CompanyPlaybackQualityQuery query, CancellationToken cancellationToken) =>
        reading.OfAsync(query.CompanyId, query.SipatId, query.Day, cancellationToken);
}
