using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The ticket that opens the renewal from the panel, what it prefills and how a renewal by boleto is let in.
/// </summary>
public sealed class RenewalTicketAndEntryTests : RenewalCases
{
    [Fact]
    public async Task Renewal_boleto_asks_the_operation_to_let_it_in_in_its_own_words()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("boleto");

        Assert.Single(scene.Mails.Rows, row => row.Kind == SiteMailKind.EntryRequested && row.Reference == scene.Order.Id);
        var letter = await new EntryRequestedLetter(scene.Orders, new FakeMailDesk()).WriteAsync(scene.Order.Id, CancellationToken.None);
        Assert.NotNull(letter);
        Assert.StartsWith("Renovação pendente: Aurora", letter.Subject, StringComparison.Ordinal);
        Assert.Equal("Renovação pendente", letter.Content.Eyebrow);
        // nobody created a password: the company had one
        Assert.DoesNotContain("senha", letter.Content.Preview + string.Join(' ', letter.Content.Opening), StringComparison.Ordinal);

        // Pix or card never waits at the door
        var paid = new RenewalScene(Closed);
        await paid.PlacedAsync("pix");
        Assert.DoesNotContain(paid.Mails.Rows, row => row.Kind == SiteMailKind.EntryRequested);
    }

    [Fact]
    public async Task Ticket_of_another_purpose_or_expired_is_refused()
    {
        var protection = new EphemeralDataProtectionProvider();
        var clock = new SteppedClock(CompanyScene.Now);
        var renewals = new ProtectedRenewalTickets(protection, Options.Create(new SiteMailOptions()), clock);
        var company = Guid.NewGuid();

        var ticket = renewals.Issue(new RenewalTicketData(company, "Bia Souza", "bia@aurora.test"));
        Assert.Equal(new RenewalTicketData(company, "Bia Souza", "bia@aurora.test"), renewals.Read(ticket));
        // an order's ticket of the same id is not a renewal's
        Assert.Null(renewals.Read(new ProtectedOrderTickets(protection).Issue(company)));
        Assert.Null(renewals.Read(ticket + "x"));
        Assert.Null(renewals.Read(null));

        clock.Now = CompanyScene.Now.AddHours(2).AddSeconds(-1);
        Assert.Equal(company, renewals.Read(ticket)?.CompanyId);
        clock.Now = CompanyScene.Now.AddHours(2);
        Assert.Null(renewals.Read(ticket));

        // and the checkout refuses it, as one of a company that is not there
        var scene = new RenewalScene(Closed);
        var refused = await scene.PlaceAsync(scene.Command("pix", "bilhete-vencido"));
        Refused.With(refused, "order.renewal.invalid", ErrorKind.Validation);
        Assert.Equal("Este link de renovação venceu. Peça outro no painel da empresa.", refused.Error.Message);
        Refused.With(await scene.PlaceAsync(scene.Command("pix", scene.RenewalTickets.Issue(Guid.NewGuid()))), "order.renewal.invalid", ErrorKind.Validation);
        Assert.Equal(0, scene.Orders.Count);
    }

    [Fact]
    public async Task Ticket_carries_who_asked_and_prefills_a_company_that_never_bought_on_the_site()
    {
        var scene = new RenewalScene(Closed);
        var contacts = new FakeRenewalContacts(new() { ["admin-1"] = ("Bia Souza", "bia@aurora.test") });
        var issued = await new IssueRenewalTicket(new FakeTenantContext(scene.CompanyId), FakeCurrentActor.Administrator, contacts, scene.RenewalTickets,
            new FakeMailDesk()).HandleAsync(new IssueRenewalTicketCommand(), CancellationToken.None);
        const string page = "https://sipat.test/contratar#renovar=";
        Assert.StartsWith(page, issued.Value, StringComparison.Ordinal);
        var ticket = issued.Value[page.Length..];

        var checkout = await Checkout(scene, ticket);

        Assert.Equal(new RenewalCheckout("Aurora", "aurora", null, "Bia Souza", "bia@aurora.test"), checkout.Value);
        // on the operation's own address there is no company to renew
        Refused.With(await new IssueRenewalTicket(new FakeTenantContext(null), FakeCurrentActor.Administrator, contacts, scene.RenewalTickets,
            new FakeMailDesk()).HandleAsync(new IssueRenewalTicketCommand(), CancellationToken.None), "order.renewal.no_company", ErrorKind.Forbidden);
    }

    [Fact]
    public async Task Last_buyer_prefills_before_who_asked()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        var checkout = await Checkout(scene, scene.RenewalTickets.Issue(new RenewalTicketData(scene.CompanyId, "Bia Souza", "bia@aurora.test")));

        Assert.Equal(new RenewalCheckout("Aurora", "aurora", "11222333000181", "Ana Lima", "ana@aurora.test"), checkout.Value);
        Refused.With(await Checkout(scene, "bilhete-vencido"), "order.renewal.invalid", ErrorKind.Validation);
    }

    private static Task<Result<RenewalCheckout>> Checkout(RenewalScene scene, string ticket) =>
        new GetRenewal(new SiteKeys(scene.Tenants, new FakePortalAddresses(), scene.RenewalTickets, new FakePartnerTickets()), scene.Orders)
            .HandleAsync(new GetRenewalQuery(ticket), CancellationToken.None);
}
