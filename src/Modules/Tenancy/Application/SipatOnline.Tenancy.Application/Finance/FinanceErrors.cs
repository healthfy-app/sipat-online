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

    public static DomainError ValueInvalid { get; } =
        new("finance.sale.value.invalid", "Informe um valor maior que zero, com no máximo dois centavos.");

    public static DomainError PeopleInvalid { get; } = new("finance.sale.people.invalid", "Informe para quantas pessoas foi a venda.");

    public static DomainError DayInvalid { get; } = new("finance.sale.day.invalid", "Confira a data da venda.");

    public static DomainError ReceivedAhead { get; } =
        new("finance.sale.received.ahead", "Uma venda já recebida não pode ter data no futuro. Deixe como a receber.");

    public static DomainError NoteTooLong { get; } = new("finance.sale.note.too_long", "A observação pode ter até 300 caracteres.");
}
