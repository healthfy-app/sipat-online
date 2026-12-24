using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What the operation's finance screen answers when it cannot show or keep something.</summary>
public static class FinanceErrors
{
    public static DomainError Forbidden { get; } =
        new("finance.forbidden", "Somente a operação pode ver e mudar o financeiro.", ErrorKind.Forbidden);

    public static DomainError CompanyNotFound { get; } = new("finance.company.not_found", "Empresa não encontrada.", ErrorKind.NotFound);

    public static DomainError SaleNotFound { get; } =
        new("finance.sale.not_found", "Esta venda não existe mais. Recarregue a página.", ErrorKind.NotFound);
}
