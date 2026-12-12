using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>Two people at the operation, the site at sipat.test and Brasília's hour.</summary>
internal sealed class FakeMailDesk : ISiteMailDesk
{
    public string Operation => "contato@sipat.test, vendas@sipat.test";

    public string Answers => "contato@sipat.test";

    public TimeSpan ClockOffset => TimeSpan.FromHours(-3);

    public TimeSpan WelcomeAfter => TimeSpan.FromMinutes(12);

    public string OrderPage(string ticket) => $"https://sipat.test/pedido#{ticket}";
}
