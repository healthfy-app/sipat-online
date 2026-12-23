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
    [InlineData("Ganhe em http://premio")]
    [InlineData("veja www.premio")]
    [InlineData("premio.com.br")]
    [InlineData("Acesse bit.ly/abc")]
    [InlineData("contato@premio.test.com")]
    [InlineData("duas\nlinhas")]
    public async Task An_address_of_a_site_goes_neither_in_the_name_nor_in_the_company(string text)
    {
        Assert.Equal(QuoteErrors.NameHasAddress, (await Register(Asked with { Name = text })).Error);
        Assert.Equal(QuoteErrors.CompanyHasAddress, (await Register(Asked with { Company = text })).Error);
        Assert.Empty(ceiling.Taken);
    }

    [Theory]
    [InlineData("J.R. Silva Ltda.")]
    [InlineData("Dr.João")]
    [InlineData("Boa Safra S.A.")]
    [InlineData("Cia. Comercial")]
    public async Task A_name_with_dots_is_still_a_name(string text) =>
        Assert.True((await Register(Asked with { Name = text, Company = text })).IsSuccess);

    [Fact]
    public async Task Only_a_cnpj_goes_in_its_place() =>
        Assert.Equal(TenancyErrors.QuoteInvalid, (await Register(Asked with { Cnpj = "premio.com.br" })).Error);

    private Task<BuildingBlocks.Domain.Result<Guid>> Register(RegisterQuoteRequestCommand command) =>
        new RegisterQuoteRequest(store, ceiling, mails, new FakeUnitOfWork([]), TimeProvider.System).HandleAsync(command, CancellationToken.None);
}
