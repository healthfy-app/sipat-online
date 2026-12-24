using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Application.UnitTests.Tenancy.Partners;

/// <summary>The e-mails about a partner that asked on the site: SIPAT Online is told while it waits, and who asked once it is approved.</summary>
public sealed class PartnerLettersTests
{
    private static readonly PartnerApplicant Waiting =
        new("revenda-sul", "Revenda Sul", "11444777000161", "11999990000", IsActive: false, AwaitingApproval: true, "Ana Prado", "ana@revenda.test");

    [Fact]
    public async Task While_it_waits_the_operation_is_told_who_asked()
    {
        var letter = await AppliedAsync(Waiting);

        Assert.NotNull(letter);
        Assert.Equal(("contato@sipat.test, vendas@sipat.test", "ana@revenda.test", "Ana Prado"), (letter.To, letter.ReplyTo, letter.ReplyToName));
        Assert.Null(await ApprovedAsync(Waiting));
    }

    [Fact]
    public async Task Approved_the_manager_that_asked_is_told_where_the_portal_is()
    {
        var approved = Waiting with { IsActive = true, AwaitingApproval = false };
        var letter = await ApprovedAsync(approved);

        Assert.NotNull(letter);
        Assert.Equal(("ana@revenda.test", "https://revenda-sul.sipat.test"), (letter.To, letter.Content.Action?.Address));
        Assert.Null(await AppliedAsync(approved));
    }

    [Fact]
    public async Task A_manager_with_a_title_is_greeted_by_the_whole_name()
    {
        var letter = await ApprovedAsync(Waiting with { IsActive = true, AwaitingApproval = false, ManagerName = "Dr. João Prado" });

        Assert.Equal("Olá, Dr. João Prado.", letter!.Content.Opening[0]);
    }

    [Fact]
    public async Task Refused_nobody_is_written_to()
    {
        var refused = Waiting with { AwaitingApproval = false };

        Assert.Null(await AppliedAsync(refused));
        Assert.Null(await ApprovedAsync(refused));
    }

    private static Task<MailLetter?> AppliedAsync(PartnerApplicant partner) =>
        new PartnerAppliedLetter(new FakePartnerQueries(partner), new FakeMailDesk(), new FakePortalAddresses()).WriteAsync(Guid.NewGuid(), CancellationToken.None);

    private static Task<MailLetter?> ApprovedAsync(PartnerApplicant partner) =>
        new PartnerApprovedLetter(new FakePartnerQueries(partner), new FakeMailDesk(), new FakePortalAddresses()).WriteAsync(Guid.NewGuid(), CancellationToken.None);
}
