using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Quotes;

public sealed class RegisterQuoteRequestTests
{
    private static readonly RegisterQuoteRequestCommand Asked = new(
        "Ana Lima", "Ana@Empresa.test", "Boa Safra S.A.", "11.222.333/0001-81", "Ouro", 200, 1780m, "20261223-OURO-200-K7M", "email", "planos");

    private readonly FakeQuoteRequestStore store = new();
    private readonly FakeQuoteMailCeiling ceiling = new();
    private readonly FakeSiteMailOutbox mails = new([], TimeProvider.System);

    [Fact]
    public async Task A_quote_by_email_takes_one_from_the_ceiling_of_its_address()
    {
        var taken = await Register(Asked);

        Assert.True(taken.Value.Emailed);
        Assert.Equal(["ana@empresa.test"], ceiling.Taken);
        Assert.Contains(mails.Rows, row => row.Kind == SiteMailKind.QuoteSent);
    }

    [Fact]
    public async Task With_no_room_left_the_quote_is_kept_and_the_operation_told_without_the_visitor_s_email()
    {
        ceiling.Left = 0;

        var taken = await Register(Asked);

        Assert.False(taken.Value.Emailed);
        Assert.Equal(QuoteRequestRules.HeldDelivery, Assert.Single(await KeptAsync()).Delivery);
        Assert.Equal([SiteMailKind.QuoteRequested], mails.Rows.Select(row => row.Kind));
    }

    [Theory]
    [InlineData("\"ana\"@empresa.test")]
    [InlineData("\"a\\na\"@empresa.test")]
    [InlineData("\"ana+2\"@empresa.test")]
    public async Task The_same_mailbox_written_another_way_counts_once(string email)
    {
        Assert.True((await Register(Asked with { Email = email })).IsSuccess);

        Assert.Equal(["ana@empresa.test"], ceiling.Taken);
    }

    [Fact]
    public async Task No_visitor_says_their_own_e_mail_was_held()
    {
        Assert.Equal(TenancyErrors.QuoteInvalid, (await Register(Asked with { Delivery = QuoteRequestRules.HeldDelivery })).Error);
        Assert.True(QuoteRequestRules.HeldDelivery.Length <= QuoteRequestRules.DeliveryLength);
    }

    [Fact]
    public async Task Past_the_ceiling_of_notices_the_quote_is_only_kept()
    {
        ceiling.NoticesLeft = 0;

        var taken = await Register(Asked with { Delivery = "pdf" });

        Assert.True(taken.IsSuccess);
        Assert.Single(await KeptAsync());
        Assert.Empty(mails.Rows);
    }

    [Fact]
    public async Task A_plus_in_the_address_is_the_same_mailbox()
    {
        await Register(Asked with { Email = "ana+orcamento@empresa.test" });

        Assert.Equal(["ana@empresa.test"], ceiling.Taken);
    }

    [Fact]
    public async Task A_quote_downloaded_sends_nothing_to_the_visitor_and_takes_nothing()
    {
        ceiling.Left = 0;

        var taken = await Register(Asked with { Delivery = "pdf" });

        Assert.True(taken.IsSuccess);
        Assert.Empty(ceiling.Taken);
    }

    [Theory]
    [InlineData("SANTOS IND.COM.LTDA")]
    [InlineData("Loja.com")]
    [InlineData("premio.vip")]
    [InlineData("SILVA E SOUZA LTDA.ME")]
    [InlineData("Padaria S.A.")]
    [InlineData("J. C. Silva & Cia. Ltda.")]
    [InlineData("contato@premio.test.com")]
    public async Task No_name_is_refused_and_it_is_kept_as_it_came(string text)
    {
        var taken = await Register(Asked with { Name = text, Company = text });

        Assert.True(taken.IsSuccess);
        var kept = Assert.Single(await KeptAsync());
        Assert.Equal((text, text), (kept.Name, kept.Company));
    }

    [Fact]
    public async Task Only_a_cnpj_goes_in_its_place() =>
        Assert.Equal(TenancyErrors.QuoteInvalid, (await Register(Asked with { Cnpj = "premio.com.br" })).Error);

    private async Task<IReadOnlyList<QuoteRequest>> KeptAsync() => (await store.PageAsync(null, null, new PageRequest(0, 10), ReadQuoteRequestPageQuery.Newest, CancellationToken.None)).Items;

    private Task<BuildingBlocks.Domain.Result<RegisteredQuote>> Register(RegisterQuoteRequestCommand command) =>
        new RegisterQuoteRequest(store, ceiling, mails, new FakeUnitOfWork([]), TimeProvider.System).HandleAsync(command, CancellationToken.None);
}
