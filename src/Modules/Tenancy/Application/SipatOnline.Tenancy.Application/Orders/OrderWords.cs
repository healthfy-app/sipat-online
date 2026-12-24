using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>How an order is put in words in the e-mails: the money, the people, the ways to pay, the name to greet and the summary of what was bought.</summary>
public static class OrderWords
{
    public static string Money(decimal value) => value.ToString("C", Portuguese.Culture);

    public static string Day(DateOnly day) => day.ToString("dd/MM/yyyy", Portuguese.Culture);

    /// <summary>What the welcome says of the term: "Sua SIPAT fica aberta até 14/02/2027."</summary>
    public static string OpenUntil(DateOnly day) => $"Sua SIPAT fica aberta até {Day(day)}.";

    /// <summary>What a renewal says of the term: "Sua SIPAT está aberta de novo até 14/02/2027."</summary>
    public static string OpenAgainUntil(DateOnly day) => $"Sua SIPAT está aberta de novo até {Day(day)}.";

    public static string Plan(SiteOrder order) => $"{order.Plan}, até {order.People.ToString("N0", Portuguese.Culture)} pessoas";

    /// <summary>The way an order asks to be paid, in the middle of a sentence.</summary>
    public static string Way(PaymentMethod method) => method switch { PaymentMethod.Pix => "Pix", PaymentMethod.Boleto => "boleto", _ => "cartão" };

    /// <summary>The ways the site takes now, as a quote says them: "Pix, cartão de crédito ou boleto".</summary>
    public static string Ways(PaymentsState state)
    {
        var said = Listed(state);
        return char.ToUpper(said[0], Portuguese.Culture) + said[1..];
    }

    /// <summary>The same ways in the middle of a sentence. With none on, a person closes the sale, by Pix.</summary>
    public static string Listed(PaymentsState state)
    {
        List<string> ways = [];
        if (state.Pix) ways.Add("Pix");
        if (state.Card) ways.Add("cartão de crédito");
        if (state.Boleto) ways.Add("boleto");
        if (ways.Count == 0) return "Pix";
        return ways.Count == 1 ? ways[0] : $"{string.Join(", ", ways[..^1])} ou {ways[^1]}";
    }

    /// <summary>"Ana Lima" is greeted as Ana; a name that starts with a title, as "Dr. João", is kept whole; without a name, nobody is named.</summary>
    public static string Greeting(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries) switch
    {
        [] => "Olá,",
        [var first, ..] => $"Olá, {(first.EndsWith('.') ? name : first)}.",
    };

    /// <summary>A purchase as SIPAT Online reads it, to let the company in or to write the invoice: who bought, how to reach them, what and for how much.</summary>
    /// <param name="payment">What else there is to say of the payment, after the value.</param>
    public static IReadOnlyList<MailFact> Sale(SiteOrder order, params IEnumerable<MailFact> payment) =>
    [
        new("Empresa", order.Buyer.Company),
        new("CNPJ", order.Buyer.Cnpj),
        new("Quem comprou", order.Buyer.Name),
        new("E-mail", order.Buyer.Email),
        new("Celular", order.Buyer.Phone),
        new("Plano", Plan(order)),
        new("Valor", Money(order.Value)),
        .. payment,
        new("Pedido", order.Number),
    ];

    /// <summary>What was bought, as the buyer reads it.</summary>
    public static IReadOnlyList<MailFact> Summary(SiteOrder order) =>
    [
        new("Empresa", order.Buyer.Company),
        new("Usuário", order.Buyer.Email),
        new("Plano", Plan(order)),
        new("Acesso", $"Uma SIPAT, com {CompanyAccess.Days} dias de acesso"),
        new("Valor", Money(order.Value)),
        new("Pedido", order.Number),
    ];
}
