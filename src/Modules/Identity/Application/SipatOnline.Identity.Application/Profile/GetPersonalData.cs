using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>What the platform keeps about whoever is signed in, as data (LGPD, art. 18).</summary>
public sealed class GetPersonalData(PersonalDataExport export) : IUseCase<GetPersonalDataQuery, PersonalData>
{
    public Task<Result<PersonalData>> HandleAsync(GetPersonalDataQuery query, CancellationToken cancellationToken) =>
        export.ReadAsync(cancellationToken);
}
