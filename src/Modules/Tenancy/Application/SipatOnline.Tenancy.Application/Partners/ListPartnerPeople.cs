using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The people of the partner's companies, 100 at a time; a company that is not the partner's is no company at all.</summary>
public sealed class ListPartnerPeople(PartnerReach reach, IPartnerReports reports) : IUseCase<PartnerPeopleQuery, PartnerPeoplePage>
{
    public async Task<Result<PartnerPeoplePage>> HandleAsync(PartnerPeopleQuery query, CancellationToken cancellationToken)
    {
        var partner = reach.Partner();
        if (!partner.IsSuccess) return Result<PartnerPeoplePage>.Failure(partner.Error);
        var asked = query with { Page = Math.Max(1, query.Page), PageSize = Math.Clamp(query.PageSize, 1, PartnerPeopleQuery.MaximumPageSize), Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim() };
        return Result<PartnerPeoplePage>.Success(await reports.PeopleAsync(partner.Value, asked, cancellationToken));
    }
}
