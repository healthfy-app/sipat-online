using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Quotes;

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

        Assert.True(taken.IsSuccess);
        Assert.Equal(["ana@empresa.test"], ceiling.Taken);
        Assert.Contains(mails.Rows, row => row.Kind == SiteMailKind.QuoteSent);
    }

    [Fact]
    public async Task With_no_room_left_nothing_is_kept_and_no_email_is_asked()
    {
        ceiling.Left = 0;

        var refused = await Register(Asked);

        Assert.Equal(QuoteErrors.Crowded, refused.Error);
        Assert.Empty(mails.Rows);
        Assert.Empty(await store.LatestAsync(10, CancellationToken.None));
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
        var kept = Assert.Single(await store.LatestAsync(10, CancellationToken.None));
        Assert.Equal((text, text), (kept.Name, kept.Company));
    }

    [Fact]
    public async Task Only_a_cnpj_goes_in_its_place() =>
        Assert.Equal(TenancyErrors.QuoteInvalid, (await Register(Asked with { Cnpj = "premio.com.br" })).Error);

    private Task<BuildingBlocks.Domain.Result<Guid>> Register(RegisterQuoteRequestCommand command) =>
        new RegisterQuoteRequest(store, ceiling, mails, new FakeUnitOfWork([]), TimeProvider.System).HandleAsync(command, CancellationToken.None);
}
