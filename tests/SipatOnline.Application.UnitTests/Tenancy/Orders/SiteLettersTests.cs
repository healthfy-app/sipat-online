using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>What each e-mail of the site says, to whom, and when it has nothing to say.</summary>
public sealed class SiteLettersTests
{
    private static readonly SiteOrder Paid = new(Guid.CreateVersion7(), CompanyScene.Now, SiteOrderStatus.Paid, CompanyPlan.Ouro, 300, 1551m,
        new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), PaymentMethod.Pix);

    private readonly FakeSiteOrderStore orders = new();
    private readonly FakeOrderTickets tickets = new();
    private readonly FakeMailDesk desk = new();
    private readonly FakePortalAddresses addresses = new();
    private readonly FakePaymentGateway gateway = new();
    private readonly FakeQuoteDocument document = new();
    private readonly BoughtCompanies companies = new([]);

    [Fact]
    public async Task The_welcome_carries_the_address_and_the_user_and_never_the_password()
    {
        await orders.AddAsync(Paid with { Status = SiteOrderStatus.Active }, CancellationToken.None);

        var letter = await Welcome();

        Assert.NotNull(letter);
        Assert.Equal(("ana@boasafra.com.br", "contato@sipat.test"), (letter.To, letter.ReplyTo));
        Assert.Equal("Boas-vindas à SIPAT Online: o portal da Boa Safra está no ar", letter.Subject);
        Assert.Equal(("Olá, Ana.", "Entrar no portal", "https://boa-safra.sipat.test"), (letter.Content.Opening[0], letter.Content.Action!.Label, letter.Content.Action.Address));
        Assert.Contains(new MailFact("Endereço", "https://boa-safra.sipat.test"), letter.Content.Facts);
        Assert.Contains(new MailFact("Usuário", "ana@boasafra.com.br"), letter.Content.Facts);
        Assert.Contains(new MailFact("Plano", "Ouro, até 300 pessoas"), letter.Content.Facts);
        Assert.Equal(4, letter.Content.Steps.Count);
        Assert.DoesNotContain("senha-da-ana", letter.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_welcome_says_until_when_the_company_is_open_once_it_has_a_date()
    {
        var company = Paid with { Status = SiteOrderStatus.Active, CompanyId = CompanyScene.CompanyId };
        await orders.AddAsync(company, CancellationToken.None);
        await companies.SaveAsync(CompanyScene.Company with { AccessUntil = new DateOnly(2027, 2, 14) }, CancellationToken.None);

        var letter = await Welcome();

        Assert.Contains("Sua SIPAT fica aberta até 14/02/2027.", letter!.Content.Opening);
    }

    [Fact]
    public async Task The_welcome_says_nothing_of_a_term_a_company_does_not_have()
    {
        await orders.AddAsync(Paid with { Status = SiteOrderStatus.Active }, CancellationToken.None);

        var letter = await Welcome();

        Assert.DoesNotContain(letter!.Content.Opening, line => line.Contains("fica aberta", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(SiteOrderStatus.Pending)]
    [InlineData(SiteOrderStatus.Paid)]
    [InlineData(SiteOrderStatus.Refunded)]
    public async Task There_is_no_welcome_without_a_portal(SiteOrderStatus status)
    {
        await orders.AddAsync(Paid with { Status = status }, CancellationToken.None);

        Assert.Null(await Welcome());
    }

    [Fact]
    public async Task The_link_to_create_the_password_is_the_buyer_s_own()
    {
        await orders.AddAsync(Paid, CancellationToken.None);

        var letter = await new OrderPaidLetter(orders, tickets, desk, companies, addresses).WriteAsync(Paid.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Equal("ana@boasafra.com.br", letter.To);
        Assert.Equal($"https://sipat.test/pedido#{tickets.Issue(Paid.Id)}", letter.Content.Action!.Address);
    }

    [Theory]
    [InlineData(SiteOrderStatus.Active)]
    [InlineData(SiteOrderStatus.Refunded)]
    public async Task Nobody_is_asked_to_create_a_password_once_it_exists_or_the_money_went_back(SiteOrderStatus status)
    {
        await orders.AddAsync(Paid with { Status = status }, CancellationToken.None);

        Assert.Null(await new OrderPaidLetter(orders, tickets, desk, companies, addresses).WriteAsync(Paid.Id, CancellationToken.None));
    }

    [Fact]
    public async Task The_sale_goes_to_the_operation_and_an_answer_goes_to_the_buyer()
    {
        await orders.AddAsync(Paid, CancellationToken.None);

        var letter = await new OrderSoldLetter(orders, desk).WriteAsync(Paid.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Equal((desk.Operation, "ana@boasafra.com.br", "Ana Lima"), (letter.To, letter.ReplyTo, letter.ReplyToName));
        Assert.Contains(new MailFact("CNPJ", "11222333000181"), letter.Content.Facts);
        Assert.Null(letter.Content.Action);
    }

    [Fact]
    public async Task A_quote_goes_to_the_operation_with_brasilia_s_hour()
    {
        var quotes = new FakeQuoteRequestStore();
        var request = new QuoteRequest(Guid.CreateVersion7(), CompanyScene.Now, "Ana Lima", "ana@boasafra.com.br", "Boa Safra", null, CompanyPlan.Ouro, 300, 1551m,
            "ORC-1", "email", "compra");
        await quotes.AddAsync(request, CancellationToken.None);

        var letter = await new QuoteRequestedLetter(quotes, desk).WriteAsync(request.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Equal((desk.Operation, "ana@boasafra.com.br"), (letter.To, letter.ReplyTo));
        Assert.Contains("em 09/12/2026, às 09:00 (horário de Brasília)", letter.Content.Opening[0], StringComparison.Ordinal);
        Assert.Null(await new QuoteRequestedLetter(quotes, desk).WriteAsync(Guid.CreateVersion7(), CancellationToken.None));
    }

    [Theory]
    [InlineData("email", "pediu para enviar por e-mail")]
    [InlineData("email-held", "pediu por e-mail, mas o e-mail não saiu (limite de envios): envie o orçamento a essa pessoa")]
    [InlineData("pdf", "baixou o PDF")]
    public async Task The_operation_reads_how_the_quote_left(string delivery, string said)
    {
        var quotes = new FakeQuoteRequestStore();
        var request = new QuoteRequest(Guid.CreateVersion7(), CompanyScene.Now, "Ana Lima", "ana@boasafra.com.br", "Boa Safra", null, CompanyPlan.Ouro, 300, 1551m,
            "ORC-4", delivery, "planos");
        await quotes.AddAsync(request, CancellationToken.None);

        var letter = await new QuoteRequestedLetter(quotes, desk).WriteAsync(request.Id, CancellationToken.None);

        Assert.Contains(new MailFact("Como saiu", said), letter!.Content.Facts);
    }

    [Fact]
    public async Task A_quote_asked_by_e_mail_goes_to_who_asked_with_the_checkout_filled()
    {
        var quotes = new FakeQuoteRequestStore();
        var request = new QuoteRequest(Guid.CreateVersion7(), CompanyScene.Now, "Ana Lima", "ana@boasafra.com.br", "Boa Safra", null, CompanyPlan.Diamante, 150, 1052m,
            "ORC-2", "email", "planos");
        await quotes.AddAsync(request, CancellationToken.None);

        var letter = await new QuoteSentLetter(quotes, desk, gateway, document).WriteAsync(request.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Equal(("ana@boasafra.com.br", "contato@sipat.test"), (letter.To, letter.ReplyTo));
        Assert.Equal("Orçamento SIPAT Online: plano Diamante, até 150 pessoas", letter.Subject);
        Assert.Equal(("Contratar este plano", "https://sipat.test/contratar?plano=Diamante&pessoas=150"), (letter.Content.Action!.Label, letter.Content.Action.Address));
        Assert.Contains(new MailFact("Validade", "até 08/01/2027"), letter.Content.Facts);
        Assert.Equal(("Orcamento-SIPAT-Online-Diamante-150-pessoas.pdf", "application/pdf"), (letter.Attachment!.Name, letter.Attachment.Type));
        Assert.Equal(FakeQuoteDocument.Bytes, letter.Attachment.Content.ToArray());
        Assert.Contains(new MailFact("Pagamento", "Pix ou boleto"), letter.Content.Facts);
        Assert.Null(await new QuoteSentLetter(quotes, desk, gateway, document).WriteAsync(Guid.CreateVersion7(), CancellationToken.None));
    }

    [Theory]
    [InlineData("SANTOS IND.COM.LTDA")]
    [InlineData("Loja.com")]
    [InlineData("premio.vip")]
    [InlineData("SILVA E SOUZA LTDA.ME")]
    [InlineData("contato@premio")]
    [InlineData("veja www premio")]
    [InlineData("http://premio")]
    [InlineData("premio。vip")]
    // disguises: a mark that goes unseen or a symbol on either side of the dot, and a dot that only looks like one
    [InlineData("premio\u034F.vip")]
    [InlineData("premio.\u034Fvip")]
    [InlineData("premio\u0301.vip")]
    [InlineData("💰.ws")]
    [InlineData("premio-.vip")]
    [InlineData("premio).vip")]
    [InlineData("premio\u2024vip")]
    // and what reads as a telephone, such as the start of the legal name of a one-person company
    [InlineData("Ligue 11 99999-9999 agora")]
    [InlineData("(31) 3333.4444")]
    [InlineData("0800123456")]
    [InlineData("12.345.678 JOAO DA SILVA")]
    public async Task A_name_that_reads_as_an_address_is_not_repeated_to_the_visitor(string text)
    {
        var letter = await QuoteByEmail(text, text);

        Assert.Contains(new MailFact("Empresa", "sua empresa"), letter.Content.Facts);
        Assert.DoesNotContain(letter.Content.Opening, paragraph => paragraph.Contains(text, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("J. C. Silva & Cia. Ltda.")]
    [InlineData("Padaria S.A.")]
    [InlineData("J.C. Silva Comércio")]
    [InlineData("Boa Safra")]
    [InlineData("Posto 24 Horas 2000")]
    public async Task Any_other_company_name_is_written_in_full(string company) =>
        Assert.Contains(new MailFact("Empresa", company), (await QuoteByEmail("Ana Lima", company)).Content.Facts);

    private async Task<MailLetter> QuoteByEmail(string name, string company)
    {
        var quotes = new FakeQuoteRequestStore();
        var request = new QuoteRequest(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch, name, "ana@boasafra.com.br", company, null, CompanyPlan.Diamante, 150, 100m,
            "ORC-3", "email", "planos");
        await quotes.AddAsync(request, CancellationToken.None);
        return (await new QuoteSentLetter(quotes, desk, gateway, document).WriteAsync(request.Id, CancellationToken.None))!;
    }

    [Theory]
    [InlineData(true, true, true, "Pix, cartão de crédito ou boleto")]
    [InlineData(true, true, false, "Pix ou cartão de crédito")]
    [InlineData(true, false, false, "Pix")]
    [InlineData(false, false, true, "Boleto")]
    [InlineData(false, false, false, "Pix")]
    public void A_quote_names_the_ways_the_site_takes(bool pix, bool card, bool boleto, string said) =>
        Assert.Equal(said, OrderWords.Ways(new PaymentsState(pix, false, card, boleto)));

    private Task<MailLetter?> Welcome() => new PortalOpenedLetter(orders, desk, addresses, companies).WriteAsync(Paid.Id, CancellationToken.None);
}
