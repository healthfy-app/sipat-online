using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Entries;

/// <summary>
/// A CNPJ that bought before: the checkout only hears whether it did, and Pendentes says of which company, so that the
/// operation can join the order to it.
/// </summary>
public sealed class KnownCompanyTests
{
    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000181", true)]
    [InlineData("98.765.432/0001-98", false)]
    [InlineData("não é um CNPJ", false)]
    [InlineData(null, false)]
    public async Task The_checkout_hears_only_whether_the_cnpj_bought_before(string? cnpj, bool known)
    {
        var scene = new JoinScene();

        var answer = await new CheckKnownCompany(scene.Known).HandleAsync(new KnownCompanyQuery(cnpj), CancellationToken.None);

        Assert.Equal(known, answer.Value);
    }

    [Fact]
    public async Task Pendentes_marks_a_new_order_of_a_customer_with_its_company()
    {
        var scene = new JoinScene();
        var order = await scene.WaitingBoletoAsync();

        var line = await scene.Lines.OfAsync(order, CancellationToken.None);

        Assert.Equal(new KnownCompany(scene.ExistingId, "Aurora"), line.Known);
    }

    [Fact]
    public async Task The_list_of_sales_marks_a_paid_card_order_of_a_customer()
    {
        // a card never waits at the door, so it is never in Pendentes: the list of sales is where the operation finds it
        var scene = new JoinScene();
        var order = await scene.PaidAsync();

        var lines = (await scene.ListSalesAsync()).Value.Items;

        Assert.Equal(new KnownCompany(scene.ExistingId, "Aurora"), lines.Single(line => line.Order.Id == order.Id).Known);
        Assert.Null(lines.Single(line => line.Order.Id == scene.First.Id).Known);
        Assert.Equal(1, scene.Known.Asked);
    }

    [Fact]
    public async Task The_order_that_opened_the_company_and_an_older_one_are_not_marked()
    {
        var scene = new JoinScene();
        var older = await scene.NewAsync(order => order with { CreatedAt = scene.First.CreatedAt.AddDays(-1) });

        var lines = await scene.Lines.OfAsync([scene.First, older], CancellationToken.None);

        Assert.All(lines, line => Assert.Null(line.Known));
    }

    [Fact]
    public async Task An_order_of_the_known_company_itself_is_not_marked()
    {
        var scene = new JoinScene();
        var renewal = await scene.NewAsync(order => order with { CompanyId = scene.ExistingId, RenewsCompanyId = scene.ExistingId });
        var own = await scene.NewAsync(order => order with { CompanyId = scene.ExistingId });

        var lines = await scene.Lines.OfAsync([renewal, own], CancellationToken.None);

        Assert.All(lines, line => Assert.Null(line.Known));
    }

    [Fact]
    public async Task The_whole_list_asks_once()
    {
        var scene = new JoinScene();
        var orders = new List<SiteOrder>();
        for (var index = 0; index < 5; index++) orders.Add(await scene.WaitingBoletoAsync());

        var lines = await scene.Lines.OfAsync(orders, CancellationToken.None);

        Assert.Equal(1, scene.Known.Asked);
        Assert.All(lines, line => Assert.Equal(scene.ExistingId, line.Known?.Id));
    }

    [Fact]
    public async Task The_newest_company_of_the_cnpj_is_the_one_named()
    {
        var scene = new JoinScene();
        var branch = Guid.NewGuid();
        scene.Known.Rows.Add(new KnownOrder(Guid.NewGuid(), JoinScene.Cnpj, scene.First.CreatedAt.AddDays(10), new KnownCompany(branch, "Aurora Filial")));
        var order = await scene.PaidAsync();

        var line = await scene.Lines.OfAsync(order, CancellationToken.None);

        Assert.Equal(branch, line.Known?.Id);
    }
}
