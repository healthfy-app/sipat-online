using System.Globalization;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>How an order is put in words in the e-mails: the money, the people, the name to greet and the summary of what was bought.</summary>
public static class OrderWords
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static string Money(decimal value) => value.ToString("C", Brazil);

    public static string Day(DateOnly day) => day.ToString("dd/MM/yyyy", Brazil);

    public static string Plan(SiteOrder order) => $"{order.Plan}, até {order.People.ToString("N0", Brazil)} pessoas";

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
