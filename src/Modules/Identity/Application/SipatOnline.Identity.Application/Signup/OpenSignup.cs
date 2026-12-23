using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>What the form of a link asks, or the form of the login page; only at the company's own address, and while it takes people.</summary>
public sealed class OpenSignup(SignupLinkFinder finder, ISignupDirectory directory) : IUseCase<OpenSignupQuery, SignupOpening>
{
    public async Task<Result<SignupOpening>> HandleAsync(OpenSignupQuery query, CancellationToken cancellationToken)
    {
        var found = await finder.FindAsync(query.Door, query.Key, cancellationToken);
        if (!found.IsSuccess) return Result<SignupOpening>.Failure(found.Error);
        var link = found.Value;
        var company = await directory.CompanyNameAsync(link.TenantId, cancellationToken);
        var units = await directory.UnitsForAsync(link, cancellationToken);
        var unit = link.UnitId is { } fixedUnit ? units.FirstOrDefault(item => item.Id == fixedUnit) : null;
        var sector = link.SectorId is { } fixedSector ? await directory.SectorAsync(fixedSector, cancellationToken) : null;
        return Result<SignupOpening>.Success(new SignupOpening(company, unit is null ? null : new SignupPlace(unit.Id, unit.Name), sector,
            sector is null ? units : units.Select(item => item with { Sectors = [] }).ToArray(),
            SignupFieldText.Of(link.Registration), SignupFieldText.Of(link.Email), SignupFieldText.Of(link.Phone), SignupFieldText.Of(link.Picture),
            link.Gate == SignupGate.RosterOnly));
    }
}
