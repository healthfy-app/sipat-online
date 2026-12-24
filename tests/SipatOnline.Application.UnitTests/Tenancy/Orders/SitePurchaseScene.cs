using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The site checkout with the gateway, the orders and the mail kept in memory, and the steps of a purchase.
/// </summary>
public abstract class SitePurchaseScene
{
    protected static readonly PlaceSiteOrderCommand Good = new("Ouro", 120, 1472, "11.222.333/0001-81", "Boa Safra", "boa-safra", "Ana Lima", "Ana@BoaSafra.com.br",
        "(11) 98888-7777", "pix");

    protected readonly List<string> journal = [];

    private protected readonly FakeSiteOrderStore orders = new();

    private protected readonly FakePaymentGateway gateway = new();

    private protected readonly FakeOrderTickets tickets = new();

    private protected readonly FakeTenantStore tenants;

    private protected readonly FakeAdministrators administrators;

    private protected readonly FakeAuditTrail audit;

    private protected readonly BoughtCompanies companies;

    private protected readonly FixedClock clock = new(CompanyScene.Now);

    private protected readonly FakePortalAddresses addresses = new();

    private protected readonly FakeSiteMailOutbox mails;

    private protected readonly JoiningUnitOfWork work;

    protected readonly AuditedChange audited;

    protected readonly AccessDates dates;

    public SitePurchaseScene()
    {
        tenants = new FakeTenantStore(journal);
        administrators = new FakeAdministrators(journal);
        audit = new FakeAuditTrail(journal);
        companies = new BoughtCompanies(journal);
        mails = new FakeSiteMailOutbox(journal, clock);
        work = new JoiningUnitOfWork(journal);
        audited = new AuditedChange(work, audit);
        dates = new AccessDates(companies, new FakeAccessHistory(), audited, clock);
    }

    protected SettlePayment Settler => new(orders, gateway, new PaidOrder(Door, orders, Renewals, mails), work,
        new LeftCharges(new FakeLooseCharges(gateway), new FakePaymentAlarm()), clock);

    protected EntryDoor Door => new(new FakeSiteEntryStore(orders), new CompanySwitch(companies, dates, audited, clock), mails, new FakeMailDesk(), Renewals, clock);

    protected RenewalAccess Renewals => new(orders, orders, companies, dates, clock);

    protected LastCharge Last => new(orders, gateway, new FakeLooseCharges(gateway), Settler, clock);

    protected NextCharge Next => new(gateway, Last, new FakeBoletoCeiling(), mails);

    protected Task<Result<SiteOrderView>> Place(PlaceSiteOrderCommand command) =>
        new PlaceSiteOrder(orders, tickets, gateway, new SiteKeys(tenants, addresses, new FakeRenewalTickets(), new FakePartnerTickets()), Next, clock)
            .HandleAsync(command, CancellationToken.None);

    protected Task<Result<bool>> Settle(string chargeId) => Settler.HandleAsync(new SettlePaymentCommand(chargeId), CancellationToken.None);

    private protected Task<Result<SiteOrderView>> Activate(string ticket, string? key = null, FakeTenantStore? store = null) =>
        new ActivateSiteOrder(orders, tickets, work,
                new SiteCompanyOpener(store ?? tenants, new NewAddress(store ?? tenants, companies, addresses), administrators, dates, audited, clock),
                mails, new FakeMailDesk())
            .HandleAsync(new ActivateSiteOrderCommand(ticket, "senha-da-ana", key), CancellationToken.None);
}
