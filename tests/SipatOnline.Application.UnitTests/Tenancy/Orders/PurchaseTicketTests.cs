using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>The tickets that open a purchase on the site: a partner's, for a company of theirs, and a renewal's.</summary>
public sealed class PurchaseTicketTests
{
    private readonly EphemeralDataProtectionProvider protection = new();
    private readonly SteppedClock clock = new(CompanyScene.Now);

    private ProtectedPartnerTickets Partners => new(protection, Options.Create(new SiteMailOptions()), clock);

    private ProtectedRenewalTickets Renewals => new(protection, Options.Create(new SiteMailOptions()), clock);

    [Fact]
    public void A_partners_ticket_lasts_two_hours_and_opens_as_nothing_else()
    {
        var partner = Guid.NewGuid();
        var ticket = Partners.Issue(partner);

        Assert.Null(Renewals.Read(ticket));
        Assert.Null(Partners.Read(Renewals.Issue(new RenewalTicketData(partner, null, null))));
        Assert.Null(Partners.Read(ticket + "x"));
        Assert.Null(Partners.Read(" "));
        Assert.Null(Partners.Read(Partners.Issue(Guid.Empty)));

        clock.Now = CompanyScene.Now.AddHours(2).AddSeconds(-1);
        Assert.Equal(partner, Partners.Read(ticket));
        clock.Now = CompanyScene.Now.AddHours(2);
        Assert.Null(Partners.Read(ticket));
    }

    /// <summary>Somebody can have a page open while a new version goes up: how a ticket is written can't change by accident.</summary>
    [Fact]
    public void A_ticket_handed_out_by_the_version_before_still_opens()
    {
        var id = Guid.NewGuid();
        var ends = CompanyScene.Now.AddHours(1).ToUnixTimeSeconds();
        var partners = protection.CreateProtector("sipat.partner-purchase").Protect($$"""{"PartnerId":"{{id}}","Ends":{{ends}}}""");
        var renewals = protection.CreateProtector("sipat.renewal")
            .Protect($$"""{"CompanyId":"{{id}}","Name":"Bia Souza","Email":"bia@aurora.test","Ends":{{ends}}}""");

        Assert.Equal(id, Partners.Read(partners));
        Assert.Equal(new RenewalTicketData(id, "Bia Souza", "bia@aurora.test"), Renewals.Read(renewals));
    }
}
