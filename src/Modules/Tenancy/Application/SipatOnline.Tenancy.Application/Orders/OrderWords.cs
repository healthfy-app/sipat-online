using System.Globalization;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>How an order is put in words in the e-mails: the money, the people, the ways to pay, the name to greet and the summary of what was bought.</summary>
public static class OrderWords
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static string Money(decimal value) => value.ToString("C", Brazil);

    public static string Day(DateOnly day) => day.ToString("dd/MM/yyyy", Brazil);

    /// <summary>What the welcome says of the term: "Sua SIPAT fica aberta até 14/02/2027."</summary>
    public static string OpenUntil(DateOnly day) => $"Sua SIPAT fica aberta até {Day(day)}.";

    /// <summary>What a renewal says of the term: "Sua SIPAT está aberta de novo até 14/02/2027."</summary>
    public static string OpenAgainUntil(DateOnly day) => $"Sua SIPAT está aberta de novo até {Day(day)}.";

    public static string Plan(SiteOrder order) => $"{order.Plan}, até {order.People.ToString("N0", Brazil)} pessoas";

    /// <summary>The ways the site takes now, as a quote says them: "Pix, cartão de crédito ou boleto".</summary>
    public static string Ways(PaymentsState state)
    {
        var said = Listed(state);
        return char.ToUpper(said[0], Brazil) + said[1..];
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

    /// <summary>"Ana Lima" is greeted as Ana; a name that starts with a title, as "Dr. João", is kept whole.</summary>
    public static string Greeting(string name)
    {
        var first = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;
        return $"Olá, {(first.EndsWith('.') ? name : first)}.";
    }

    public static IReadOnlyList<MailFact> Summary(SiteOrder order) =>
    [
        new("Empresa", order.Buyer.Company),
        new("Usuário", order.Buyer.Email),
        new("Plano", Plan(order)),
        new("Acesso", "Uma SIPAT, com 30 dias de acesso"),
        new("Valor", Money(order.Value)),
        new("Pedido", order.Number),
    ];
}
