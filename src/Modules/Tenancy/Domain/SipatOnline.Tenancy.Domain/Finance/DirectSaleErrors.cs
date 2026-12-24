using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Finance;

/// <summary>Why a sale written by hand is not taken as it was typed.</summary>
public static class DirectSaleErrors
{
    public static DomainError ValueInvalid { get; } =
        new("finance.sale.value.invalid", "Informe um valor maior que zero, com no máximo dois centavos.");

    public static DomainError PeopleInvalid { get; } = new("finance.sale.people.invalid", "Informe para quantas pessoas foi a venda.");

    public static DomainError DayInvalid { get; } = new("finance.sale.day.invalid", "Confira a data da venda.");

    public static DomainError ReceivedAhead { get; } =
        new("finance.sale.received.ahead", "Uma venda já recebida não pode ter data no futuro. Deixe como a receber.");

    public static DomainError NoteTooLong { get; } = new("finance.sale.note.too_long", $"A observação pode ter até {DirectSaleLengths.Note} caracteres.");
}
