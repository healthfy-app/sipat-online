using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What the buyer is told when a card does not pay the order. A refusal says what to do next, in the site's own words:
/// what the bank answered is never repeated to the page.
/// </summary>
public static class CardErrors
{
    private static readonly DomainError Declined =
        new("order.card.declined", "O banco não autorizou o pagamento. Tente outro cartão ou pague com Pix.", ErrorKind.Unprocessable);

    private static readonly DomainError WrongData =
        new("order.card.data", "O banco não reconheceu os dados do cartão. Confira o número, a validade e o código de segurança.", ErrorKind.Unprocessable);

    private static readonly DomainError CallBank =
        new("order.card.bank", "O banco não autorizou o pagamento. Fale com a central do seu cartão ou pague com Pix.", ErrorKind.Unprocessable);

    private static readonly DomainError BankAway =
        new("order.card.later", "O banco não respondeu agora. Tente de novo em alguns minutos ou pague com Pix.", ErrorKind.Unprocessable);

    private static readonly DomainError NeverThisCard =
        new("order.card.never", "Este cartão não pode ser usado nesta compra. Use outro cartão ou pague com Pix.", ErrorKind.Unprocessable);

    private static readonly DomainError NotTaken =
        new("order.card.not_taken", "Não foi possível processar o cartão agora. Tente de novo; se continuar, pague com Pix.", ErrorKind.Unprocessable);

    public static DomainError Off { get; } =
        new("order.card.off", "O pagamento com cartão não está disponível agora. Pague com Pix ou fale com a gente no WhatsApp.", ErrorKind.Unavailable);

    public static DomainError Invalid { get; } = new("order.card.invalid", "Não foi possível ler o cartão. Confira os dados e tente de novo.");

    /// <summary>The Pix of the order could not be taken back: charged to a card as well, the purchase might be paid twice.</summary>
    public static DomainError PixOpen { get; } =
        new("order.card.pix_open", "O Pix deste pedido ainda vale, e não conseguimos cancelar agora. Pague com ele, ou tente o cartão quando ele vencer, em até 1 hora.", ErrorKind.Conflict);

    /// <summary>The order tried as many cards as one order may.</summary>
    public static DomainError Spent { get; } =
        new("order.card.spent", "Este pedido já teve muitas tentativas com cartão. Pague com Pix ou fale com a gente no WhatsApp.", ErrorKind.TooManyRequests);

    /// <summary>The site, or the address the request came from, tried as many cards as it may in this stretch of time.</summary>
    public static DomainError Crowded { get; } =
        new("order.card.crowded", "Há muitas tentativas de pagamento com cartão neste momento. Tente de novo mais tarde ou pague com Pix.", ErrorKind.TooManyRequests);

    public static DomainError Refused(CardRefusal why) => why switch
    {
        CardRefusal.WrongData => WrongData,
        CardRefusal.CallBank => CallBank,
        CardRefusal.BankAway => BankAway,
        CardRefusal.NeverThisCard => NeverThisCard,
        CardRefusal.NotTaken => NotTaken,
        _ => Declined,
    };
}
