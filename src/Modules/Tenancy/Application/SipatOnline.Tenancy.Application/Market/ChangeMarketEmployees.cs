using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation learned how many people work at a company of the market, and writes it down. No public list says it.</summary>
public sealed class ChangeMarketEmployees(OperationDesk operation, IMarketCompanyStore store) : IUseCase<ChangeMarketEmployeesCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeMarketEmployeesCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return TenancyErrors.MarketForbidden;
        if (command.Employees is < 1 or > MarketCompanyRules.MostEmployees) return TenancyErrors.MarketFiguresInvalid;
        if (await store.FindAsync(command.Id, cancellationToken) is not { } company) return TenancyErrors.MarketNotFound;

        return await operation.KeepAsync(
            async token => await store.ChangeEmployeesAsync(company.Id, command.Employees, MarketCompanyRules.SizeOf(command.Employees), token)
                ? Done.Success
                : TenancyErrors.MarketNotFound,
            (lines, _) => lines.In(null, MarketAuditActions.EmployeesChanged, MarketAuditActions.Subject, company.Id,
                $"{company.Name} · {People(company.Figures?.Employees)}→{People(command.Employees)}"),
            cancellationToken);
    }

    private static string People(int? employees) => employees?.ToString(CultureInfo.InvariantCulture) ?? "sem número";
}
