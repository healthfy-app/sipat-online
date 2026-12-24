using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>What the e-mails of a purchase by boleto say, to whom, and when they have nothing to say.</summary>
public sealed class BoletoLettersTests
{
    private const string Line = "38090.10006 00001.122084 33949.490990 5 11690000003199";

    /// <summary>Issued today, in the buyer's hands, with nobody's password yet.</summary>
    private static readonly SiteOrder Issued = new(Guid.CreateVersion7(), CompanyScene.Now, SiteOrderStatus.Pending, CompanyPlan.Ouro, 300, 1551m,
        new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), PaymentMethod.Boleto,
        new PaymentCharge("pay_1", null, null, null, CompanyScene.Now.AddDays(35), FakePaymentGateway.Slip), Entry: EntryStatus.Waiting);

    private readonly FakeSiteOrderStore orders = new();
    private readonly FakeOrderTickets tickets = new();
    private readonly FakeMailDesk desk = new();

    [Fact]
    public async Task The_boleto_goes_to_the_buyer_with_its_line_and_the_link_to_create_the_password()
    {
        var letter = await Boleto(Issued);

        Assert.NotNull(letter);
        Assert.Equal(("ana@boasafra.com.br", "Boleto da SIPAT da Boa Safra: vence em 14/12/2026"), (letter.To, letter.Subject));
        Assert.Contains(new MailFact("Linha digitável", Line), letter.Content.Facts);
        Assert.Contains(new MailFact("Vencimento", "14/12/2026"), letter.Content.Facts);
        Assert.Equal($"https://sipat.test/pedido#{tickets.Issue(Issued.Id)}", letter.Content.Action!.Address);
        Assert.Contains("cria a sua senha", letter.Content.Action.Note, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_boleto_that_was_paid_replaced_or_ended_is_not_sent()
    {
        Assert.Null(await Boleto(Issued with { Status = SiteOrderStatus.Paid }));
        Assert.Null(await Boleto(Issued with { Charge = new PaymentCharge("pay_2", null, null, "codigo") }));
        Assert.Null(await Boleto(Issued with { Charge = Issued.Charge! with { Until = CompanyScene.Now } }));
    }

    [Fact]
    public async Task The_operation_hears_of_a_company_that_waits_and_answers_to_the_buyer()
    {
        var letter = await Entry(Issued with { CompanyId = CompanyScene.CompanyId });

        Assert.NotNull(letter);
        Assert.Equal((desk.Operation, "ana@boasafra.com.br", "Ana Lima"), (letter.To, letter.ReplyTo, letter.ReplyToName));
        Assert.Equal("https://ops.sipat.test/platform/pendentes", letter.Content.Action!.Address);
        Assert.Contains(new MailFact("Vencimento do boleto", "14/12/2026"), letter.Content.Facts);

        // already let in, or with nobody to let in yet
        Assert.Null(await Entry(Issued with { CompanyId = CompanyScene.CompanyId, Entry = EntryStatus.Allowed }));
        Assert.Null(await Entry(Issued));
    }

    [Fact]
    public async Task The_welcome_of_a_company_let_in_before_it_paid_says_what_it_owes()
    {
        var waiting = Issued with { CompanyId = CompanyScene.CompanyId };

        var letter = await Welcome(waiting with { Entry = EntryStatus.Allowed });

        Assert.NotNull(letter);
        Assert.Contains(new MailFact("Pagamento", "Boleto com vencimento em 14/12/2026, ainda não confirmado pelo banco"), letter.Content.Facts);
        Assert.Null(await Welcome(waiting));
        Assert.Null(await Welcome(waiting with { Entry = EntryStatus.Blocked }));
        Assert.Null(await Welcome(Issued with { Entry = EntryStatus.Allowed }));
        // one that has paid owes nothing
        var paid = await Welcome(waiting with { Entry = EntryStatus.Allowed, Status = SiteOrderStatus.Active });
        Assert.DoesNotContain(paid!.Content.Facts, fact => fact.Label == "Pagamento");
    }

    [Fact]
    public async Task Who_was_already_in_hears_that_the_boleto_was_paid()
    {
        var paid = Issued with { Status = SiteOrderStatus.Active, CompanyId = CompanyScene.CompanyId, Entry = EntryStatus.Allowed };

        var letter = await Receipt(paid);

        Assert.NotNull(letter);
        Assert.StartsWith("Pagamento confirmado: pedido 20261209-", letter.Subject, StringComparison.Ordinal);
        Assert.Null(letter.Content.Action);
        // whoever the operation keeps out is not told that everything is settled
        var blocked = await Receipt(paid with { Entry = EntryStatus.Blocked });
        Assert.Contains("ainda não foi liberada", blocked!.Content.Opening[1], StringComparison.Ordinal);
        // and who has no password yet is asked to create it, as with any payment
        Assert.NotNull((await Receipt(Issued with { Status = SiteOrderStatus.Paid, Entry = EntryStatus.Allowed }))!.Content.Action);
    }

    [Fact]
    public async Task The_operation_reads_whether_the_bank_or_itself_said_the_boleto_was_paid()
    {
        var paid = Issued with { Status = SiteOrderStatus.Active, CompanyId = CompanyScene.CompanyId, Entry = EntryStatus.Allowed };

        Assert.Contains("O boleto do pedido", (await Sold(paid))!.Content.Opening[0], StringComparison.Ordinal);
        Assert.Contains("marcado como pago pela operação", (await Sold(paid with { PaidByHand = true }))!.Content.Opening[0], StringComparison.Ordinal);
        Assert.DoesNotContain("criar o acesso", (await Sold(paid))!.Content.Opening[0], StringComparison.Ordinal);
    }

    private Task<MailLetter?> Boleto(SiteOrder order) =>
        Write(new BoletoIssuedLetter(orders, tickets, desk, new FixedClock(CompanyScene.Now)), order);

    private Task<MailLetter?> Entry(SiteOrder order) => Write(new EntryRequestedLetter(orders, desk), order);

    private Task<MailLetter?> Welcome(SiteOrder order) => Write(new PortalOpenedLetter(orders, desk, new FakePortalAddresses(), new BoughtCompanies([])), order);

    private Task<MailLetter?> Receipt(SiteOrder order) => Write(new OrderPaidLetter(orders, tickets, desk, new BoughtCompanies([]), new FakePortalAddresses()), order);

    private Task<MailLetter?> Sold(SiteOrder order) => Write(new OrderSoldLetter(orders, desk), order);

    private async Task<MailLetter?> Write(ISiteMailWriter writer, SiteOrder order)
    {
        var one = order with { Id = Guid.CreateVersion7() };
        // the link is the order's own, and the test reads it by the id it knows
        if (writer is BoletoIssuedLetter) one = order;
        if (await orders.FindAsync(one.Id, CancellationToken.None) is null) await orders.AddAsync(one, CancellationToken.None);
        else await orders.Change(one.Id, _ => one);
        return await writer.WriteAsync(one.Id, CancellationToken.None);
    }
}
