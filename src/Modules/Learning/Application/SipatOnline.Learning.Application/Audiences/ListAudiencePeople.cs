using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>Who is behind a number of <see cref="CountTrainingAudience"/>, by name: both come from what the audience finds.</summary>
public sealed class ListAudiencePeople(ITenantContext tenant, AudienceFinding finding, ITrainingAudiences audiences)
    : IUseCase<AudiencePeopleQuery, Page<PersonInPlace>>
{
    public async Task<Result<Page<PersonInPlace>>> HandleAsync(AudiencePeopleQuery query, CancellationToken cancellationToken)
    {
        var company = tenant.Company();
        if (!company.IsSuccess) return company.Error;

        var found = await finding.InAsync(company.Value.Value, query.Targets, cancellationToken);
        var asked = query.LeftOut ? found.LeftOutUnplaced : found.Receiving;
        return Result<Page<PersonInPlace>>.Success(await audiences.NamedAsync(company.Value.Value, [.. asked.Select(person => person.Id)], query.List, cancellationToken));
    }
}
