using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>Two people at the operation, the site at sipat.test and Brasília's hour.</summary>
internal sealed class FakeMailDesk : ISiteMailDesk
{
    public string Operation => "contato@sipat.test, vendas@sipat.test";

    public string Answers => "contato@sipat.test";

    public TimeSpan ClockOffset => TimeSpan.FromHours(-3);

    public TimeSpan WelcomeAfter => TimeSpan.FromMinutes(12);

    public string ChatAddress => "https://chat.test";

    public string Site => "https://sipat.test";

    public string EntriesPage => "https://ops.sipat.test/platform/pendentes";

    public string OrderPage(string ticket) => $"https://sipat.test/pedido#{ticket}";

    public string BuyPage(string plan, int people) => $"https://sipat.test/contratar?plano={plan}&pessoas={people}";

    public string RenewPage(string ticket) => $"https://sipat.test/contratar?renovar={ticket}";

    public string PartnerPage(string ticket) => $"https://sipat.test/contratar?parceiro={ticket}";
}
