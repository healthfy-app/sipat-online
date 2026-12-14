using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the buyer is told when an order cannot be paid by boleto, or its file is not there.</summary>
public static class BoletoErrors
{
    /// <summary>A CNPJ may have letters since 2026, and the gateway's boleto takes numbers only.</summary>
    public static DomainError NumbersOnly { get; } =
        new("order.boleto.document", "O boleto ainda não aceita CNPJ com letras. Pague de outra forma ou fale com a gente no WhatsApp.", ErrorKind.Unprocessable);

    /// <summary>The site, or the address the request came from, issued as many boletos as it may in this stretch of time.</summary>
    public static DomainError Crowded { get; } =
        new("order.boleto.crowded", "Há muitos boletos sendo emitidos neste momento. Tente de novo mais tarde ou pague de outra forma.", ErrorKind.TooManyRequests);

    /// <summary>The boleto could not be taken back: charged to a card as well, the purchase might be paid twice.</summary>
    public static DomainError StillOpen { get; } =
        new("order.boleto.open", "O boleto deste pedido ainda vale, e não conseguimos cancelar agora. Pague o boleto ou tente de novo em alguns minutos.", ErrorKind.Conflict);

    /// <summary>The boleto is not within the gateway's reach any more, as after the operation turned the boletos off: trying again does not help.</summary>
    public static DomainError OutOfReach { get; } =
        new("order.boleto.unreachable", "O boleto deste pedido ainda vale, e não dá para cancelar por aqui. Pague o boleto ou fale com a gente no WhatsApp.", ErrorKind.Conflict);

    /// <summary>A boleto the buyer never saw was issued, and could not be taken back: the purchase might be paid twice.</summary>
    public static DomainError Loose { get; } =
        new("order.boleto.loose", "O boleto que você pediu ainda está sendo registrado, e não conseguimos cancelar agora. Tente de novo em alguns minutos ou fale com a gente no WhatsApp.",
            ErrorKind.Conflict);

    public static DomainError NoFile { get; } =
        new("order.boleto.file", "O PDF do boleto ainda não está pronto. Tente de novo em alguns minutos ou pague pela linha digitável.", ErrorKind.Unavailable);
}
