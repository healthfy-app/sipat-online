using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The operation writes down a sale it made to a company outside the site. The answer is the sale's id.</summary>
public sealed class RegisterDirectSale(ICurrentActor actor, ITenantContext tenantContext, IDirectSaleStore sales, IFinanceQueries finance,
    IAuditTrail audit, TimeProvider clock) : IUseCase<RegisterDirectSaleCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<Guid>.Failure(FinanceErrors.Forbidden);
        if (DirectSaleRules.Refusal(command.Terms, FinanceCalendar.Today(clock)) is { } refusal) return Result<Guid>.Failure(refusal);
        if (await finance.CompanyAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<Guid>.Failure(FinanceErrors.CompanyNotFound);

        var sale = new DirectSale(Guid.NewGuid(), company.Id, company.Name, command.Terms.Value, command.Terms.People, command.Terms.Day,
            command.Terms.Received, DirectSaleRules.Note(command.Terms.Note), clock.GetUtcNow());
        await audit.WriteSaleChangeAsync(actor, sale.Id, "finance.sale.registered", clock, cancellationToken);
        await sales.AddAsync(sale, cancellationToken);
        return Result<Guid>.Success(sale.Id);
    }
}
