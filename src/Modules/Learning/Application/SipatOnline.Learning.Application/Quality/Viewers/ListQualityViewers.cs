using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <summary>The people behind a number of the operation's video quality page.</summary>
public sealed class ListQualityViewers(CompanyQualityReading reading, IQualityViewers viewers) : IUseCase<QualityViewersQuery, Page<QualityViewer>>
{
    public async Task<Result<Page<QualityViewer>>> HandleAsync(QualityViewersQuery query, CancellationToken cancellationToken)
    {
        var company = await reading.CompanyAsync(query.CompanyId, query.SipatId, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        return Result<Page<QualityViewer>>.Success(company.Value.SessionsOf(query.SipatId, query.Day) is { } sessions
            ? await viewers.InAsync(sessions, query.Cut, query.List, cancellationToken)
            : query.List.Page.Of<QualityViewer>([], 0));
    }
}
