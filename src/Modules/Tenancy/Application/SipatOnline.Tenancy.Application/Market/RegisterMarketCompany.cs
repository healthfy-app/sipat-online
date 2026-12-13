using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// The operation writes down a company of the market. It always says where the information was read: a company with no
/// reference is not kept, so everything on the map can be checked.
/// </summary>
public sealed class RegisterMarketCompany(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store, TimeProvider clock)
    : IUseCase<RegisterMarketCompanyCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterMarketCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<Guid>.Failure(TenancyErrors.MarketForbidden);

        var name = MarketCompanyRules.Optional(command.Name);
        if (name is null || name.Length > MarketCompanyRules.NameLength) return Result<Guid>.Failure(TenancyErrors.MarketNameInvalid);
        if (command.CityCode is < MarketCompanyRules.FirstCityCode or > MarketCompanyRules.LastCityCode) return Result<Guid>.Failure(TenancyErrors.CityInvalid);
        if (!Enum.TryParse<MarketCompanySize>(command.Size, ignoreCase: true, out var size) || !Enum.IsDefined(size))
            return Result<Guid>.Failure(TenancyErrors.MarketSizeInvalid);

        var source = MarketCompanyRules.Optional(command.Source);
        if (source is null || source.Length > MarketCompanyRules.SourceLength) return Result<Guid>.Failure(TenancyErrors.MarketSourceInvalid);
        var sourceUrl = MarketCompanyRules.Optional(command.SourceUrl);
        if (sourceUrl is not null && (sourceUrl.Length > MarketCompanyRules.SourceUrlLength || !MarketCompanyRules.IsWebAddress(sourceUrl)))
            return Result<Guid>.Failure(TenancyErrors.MarketSourceUrlInvalid);

        var contact = MarketCompanyRules.Optional(command.Contact);
        var note = MarketCompanyRules.Optional(command.Note);
        if (contact?.Length > MarketCompanyRules.ContactLength || note?.Length > MarketCompanyRules.NoteLength)
            return Result<Guid>.Failure(TenancyErrors.MarketTextTooLong);

        var company = new MarketCompany(Guid.CreateVersion7(), clock.GetUtcNow(), name, command.CityCode, size, contact, source, sourceUrl, note);
        await store.AddAsync(company, cancellationToken);
        return Result<Guid>.Success(company.Id);
    }
}
