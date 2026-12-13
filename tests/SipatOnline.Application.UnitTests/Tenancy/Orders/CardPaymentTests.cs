using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// An order paid with a card typed on the site: charged once whatever is clicked, paid only when the gateway confirms it,
/// and never a way to test cards that are not the buyer's.
/// </summary>
public sealed class CardPaymentTests
{
    private const string Token = "card_t/AIChh82EgN440hTW8vQq";
    private const string Address = "203.0.113.7";

    private static readonly CardTerms Terms = new("98765432000198", "tok-do-checkout-9f3a", 3);

    private static readonly PlaceSiteOrderCommand Good = new("Ouro", 120, 981, "11.222.333/0001-81", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br",
        "(11) 98888-7777", "card");

    private readonly List<string> journal = [];
    private readonly SteppedClock clock = new(CompanyScene.Now);
    private readonly FakeOrderTickets tickets = new();
    private readonly FakeCardCeiling ceiling = new();
    private readonly FakeSiteOrderStore orders;
    private readonly FakePaymentGateway gateway;
    private readonly FakeSiteMailOutbox mails;

    public CardPaymentTests()
    {
        orders = new FakeSiteOrderStore(clock);
        // as PicPay: by itself it charges a Pix, and a card only with the terms the operation gave
        gateway = new FakePaymentGateway { Card = Terms, Clock = clock, Boletos = false };
        mails = new FakeSiteMailOutbox(journal, clock);
    }

    [Fact]
    public async Task An_order_for_a_card_is_kept_without_a_charge_until_the_card_comes()
    {
        var view = (await Place(Good)).Value;

        Assert.Equal((PaymentMethod.Card, (PaymentCharge?)null, 0), (orders.Only.Method, orders.Only.Charge, orders.Only.CardAttempts));
        Assert.False(view.Confirming);
        Assert.Empty(gateway.Payments);

        // without the terms of the card, a gateway that charges by Pix takes no order for one
        gateway.Card = null;
        Refused.With(await Place(Good), "order.invalid", ErrorKind.Validation);
    }

    [Fact]
    public async Task The_same_request_sent_again_for_a_pix_is_the_same_order_now_with_a_pix()
    {
        var request = Good with { Request = Guid.NewGuid() };
        await Place(request);

        var again = (await Place(request with { Method = "pix" })).Value;

        Assert.Equal((1, PaymentMethod.Pix, "codigo"), (orders.Count, orders.Only.Method, again.Order.Charge!.PixCode));
    }

    [Fact]
    public async Task A_card_that_is_charged_pays_the_order_at_the_orders_own_price()
    {
        var ticket = (await Place(Good)).Value.Ticket;

        var paid = await Pay(ticket, installments: 3);

        Assert.Equal((SiteOrderStatus.Paid, false), (paid.Value.Order.Status, paid.Value.Confirming));
        Assert.Equal(("pay_1", new CardPayment(Token, 3, Address)), Assert.Single(gateway.Cards));
        Assert.Equal((PaymentMethod.Card, 1, 981m), (orders.Only.Method, orders.Only.CardAttempts, Assert.Single(gateway.Payments).Value));
        Assert.Equal(new[] { "begin", "mail:OrderPaid", "mail:OrderSold", "commit" }, journal);
    }

    [Fact]
    public async Task A_card_charged_for_less_than_the_order_pays_nothing()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardCharged = 980.99m;

        var sent = await Pay(ticket);

        // what the gateway says of the card is not taken on trust: the order is settled by what it keeps, asked again
        Assert.Equal((SiteOrderStatus.Pending, true), (orders.Only.Status, sent.Value.Confirming));
        Assert.Empty(journal);
    }

    [Theory]
    [InlineData(CardRefusal.Declined, "order.card.declined")]
    [InlineData(CardRefusal.WrongData, "order.card.data")]
    [InlineData(CardRefusal.CallBank, "order.card.bank")]
    [InlineData(CardRefusal.BankAway, "order.card.later")]
    [InlineData(CardRefusal.NeverThisCard, "order.card.never")]
    [InlineData(CardRefusal.NotTaken, "order.card.not_taken")]
    public async Task A_card_that_is_refused_says_what_to_do_and_the_order_may_be_paid_at_once(CardRefusal why, string code)
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Refused(why);

        Refused.With(await Pay(ticket), code, ErrorKind.Unprocessable);

        Assert.Equal((SiteOrderStatus.Pending, 1), (orders.Only.Status, orders.Only.CardAttempts));
        Assert.False((await Find(ticket, check: false)).Value.Confirming);
        gateway.CardAnswer = CardAnswer.Paid;
        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
        Assert.Equal(new[] { "pay_1", "pay_2" }, gateway.Cards.Select(card => card.ChargeId));
    }

    [Fact]
    public async Task A_card_without_an_answer_holds_the_order_and_nothing_else_is_charged_meanwhile()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Unknown;

        var sent = await Pay(ticket);

        Assert.Equal((SiteOrderStatus.Pending, true), (sent.Value.Order.Status, sent.Value.Confirming));
        // another card and a Pix wait for that answer: the first card may yet be charged
        Assert.True((await Pay(ticket)).Value.Confirming);
        Assert.True((await Change(ticket, "pix")).Value.Confirming);
        Assert.True((await Find(ticket, check: true)).Value.Confirming);
        Assert.Equal((1, 0, 1), (gateway.Cards.Count, gateway.Payments.Count, orders.Only.CardAttempts));

        // the answer was lost on the way and the card was charged: the page's next question finds it
        gateway.Keep("pay_1", orders.Only, PaymentState.Paid);
        var found = await Find(ticket, check: true);
        Assert.Equal((SiteOrderStatus.Paid, false), (found.Value.Order.Status, found.Value.Confirming));
    }

    [Fact]
    public async Task A_card_the_gateway_never_heard_of_frees_the_order_once_its_time_is_over()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Unknown;
        await Pay(ticket);

        clock.Now += FakePaymentGateway.CardHold;

        Assert.False((await Find(ticket, check: true)).Value.Confirming);
        gateway.CardAnswer = CardAnswer.Paid;
        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
        Assert.Equal(new[] { "pay_1", "pay_2" }, gateway.Cards.Select(card => card.ChargeId));
    }

    [Fact]
    public async Task A_card_the_gateway_is_still_working_on_holds_the_order_however_long_it_takes()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Unknown;
        await Pay(ticket);
        gateway.Keep("pay_1", orders.Only, PaymentState.Waiting);
        clock.Now += FakePaymentGateway.CardHold + FakePaymentGateway.CardHold;

        Assert.True((await Pay(ticket)).Value.Confirming);
        Assert.True((await Change(ticket, "pix")).Value.Confirming);
        Assert.Single(gateway.Cards);

        gateway.Set("pay_1", PaymentState.Ended);
        Assert.Equal("codigo", (await Change(ticket, "pix")).Value.Order.Charge!.PixCode);
    }

    [Fact]
    public async Task A_charge_given_back_before_the_order_was_paid_leaves_it_waiting()
    {
        // a card the bank took and then undid by itself: there is nothing to refund, and the buyer may pay again
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Unknown;
        await Pay(ticket);
        gateway.Keep("pay_1", orders.Only, PaymentState.Returned);

        Assert.Equal(SiteOrderStatus.Pending, (await Find(ticket, check: true)).Value.Order.Status);
        gateway.CardAnswer = CardAnswer.Paid;
        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
    }

    [Fact]
    public async Task Two_clicks_at_once_send_the_card_once()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        // the second click reads the order before the first has kept its try
        orders.Meanwhile = () => Pay(ticket);

        var late = await Pay(ticket);

        Assert.Single(gateway.Cards);
        Assert.Equal((SiteOrderStatus.Paid, 1), (orders.Only.Status, orders.Only.CardAttempts));
        Assert.True(late.Value.Confirming);
    }

    [Fact]
    public async Task An_order_tries_a_few_cards_and_then_no_more()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Refused(CardRefusal.Declined);
        for (var tried = 0; tried < PayByCard.MostAttempts; tried++) Refused.With(await Pay(ticket), "order.card.declined", ErrorKind.Unprocessable);

        gateway.CardAnswer = CardAnswer.Paid;
        Refused.With(await Pay(ticket), "order.card.spent", ErrorKind.TooManyRequests);
        Assert.Equal(PayByCard.MostAttempts, gateway.Cards.Count);
        // the order can still be paid, by Pix
        Assert.Equal("codigo", (await Change(ticket, "pix")).Value.Order.Charge!.PixCode);
    }

    [Fact]
    public async Task Only_so_many_cards_are_sent_at_a_time_and_each_is_counted_to_the_address_it_came_from()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        ceiling.Left = 0;

        Refused.With(await Pay(ticket), "order.card.crowded", ErrorKind.TooManyRequests);
        // nothing of the order is spent by a try the ceiling did not let through
        Assert.Equal((0, 0), (gateway.Cards.Count, orders.Only.CardAttempts));

        ceiling.Left = 1;
        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
        Assert.Equal(Address, Assert.Single(ceiling.Taken));

        // what is not a card, or is of an order already paid, takes nothing from the ceiling
        ceiling.Left = 5;
        await Pay(ticket);
        await Pay(ticket, token: "com espaço");
        Assert.Equal(5, ceiling.Left);
    }

    [Fact]
    public async Task A_buyer_who_leaves_while_the_card_is_charged_stops_nothing()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        using var leaving = new CancellationTokenSource();
        // the page is closed the moment the try is kept, before the card goes to the gateway
        orders.Meanwhile = leaving.CancelAsync;

        var paid = await new PayByCard(orders, tickets, gateway, Last, orders, ceiling)
            .HandleAsync(new PayByCardCommand(ticket, Token, 1, Address), leaving.Token);

        // the card was sent all the same, and the order knows it was paid: nobody has to come back for that
        Assert.Equal((SiteOrderStatus.Paid, 1), (paid.Value.Order.Status, gateway.Cards.Count));
        Assert.Equal(SiteOrderStatus.Paid, orders.Only.Status);
    }

    [Fact]
    public async Task A_pix_the_buyer_still_holds_is_taken_back_when_the_card_is_sent()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;

        var paid = await Pay(ticket);

        Assert.Equal((SiteOrderStatus.Paid, PaymentMethod.Card, "pay_2"), (paid.Value.Order.Status, orders.Only.Method, orders.Only.Charge!.Id));
        Assert.Equal("pay_1", Assert.Single(gateway.Cancelled));
    }

    [Fact]
    public async Task A_pix_paid_in_the_meantime_settles_the_order_and_no_card_is_charged()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);

        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
        Assert.Empty(gateway.Cards);
    }

    [Fact]
    public async Task While_the_pix_cannot_be_taken_back_no_card_is_charged()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;
        gateway.TakesBack = false;

        Refused.With(await Pay(ticket), "order.card.pix_open", ErrorKind.Conflict);
        Assert.Equal((0, "pay_1", PaymentMethod.Pix), (gateway.Cards.Count, orders.Only.Charge!.Id, orders.Only.Method));

        // and the Pix the buyer holds still pays the order
        gateway.Set("pay_1", PaymentState.Paid);
        Assert.Equal(SiteOrderStatus.Paid, (await Find(ticket, check: true)).Value.Order.Status);
    }

    [Fact]
    public async Task A_refused_card_does_not_end_a_pix_that_took_its_id_first()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;

        await orders.EndAsync(orders.Only.Id, "pay_1", CancellationToken.None);

        Assert.Null(orders.Only.Charge!.Until);
        Assert.Equal(SiteOrderStatus.Pending, (await Find(ticket, check: true)).Value.Order.Status);
    }

    [Fact]
    public async Task A_notice_read_before_the_pix_was_given_back_does_not_pay_the_order_after_the_card_took_its_place()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Refused(CardRefusal.Declined);
        gateway.Set("pay_1", PaymentState.Paid);
        // the notice read the Pix as paid; before it marks the order, the Pix is given back and a card, refused, takes its place
        orders.BeforePaid = async () =>
        {
            gateway.Set("pay_1", PaymentState.Waiting);
            Refused.With(await Pay(ticket), "order.card.declined", ErrorKind.Unprocessable);
        };

        await Settler.HandleAsync(new SettlePaymentCommand("pay_1"), CancellationToken.None);

        Assert.Equal((SiteOrderStatus.Pending, "pay_2"), (orders.Only.Status, orders.Only.Charge!.Id));
    }

    [Fact]
    public async Task A_pix_paid_on_top_of_the_card_is_reported_and_one_payment_told_twice_is_not()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;
        Assert.Equal(SiteOrderStatus.Paid, (await Pay(ticket)).Value.Order.Status);
        await Settler.HandleAsync(new SettlePaymentCommand("pay_2"), CancellationToken.None);
        Assert.Empty(alarm.Raised);

        gateway.Set("pay_1", PaymentState.Paid);
        await Settler.HandleAsync(new SettlePaymentCommand("pay_1"), CancellationToken.None);

        Assert.Equal(new[] { "pay_1" }, alarm.Raised);
        Assert.Equal((SiteOrderStatus.Paid, "pay_2"), (orders.Only.Status, orders.Only.Charge!.Id));
    }

    [Fact]
    public async Task The_charge_that_paid_is_the_orders_from_then_on_and_given_back_it_undoes_the_purchase()
    {
        var ticket = (await Place(Good with { Method = "pix" })).Value.Ticket;
        gateway.CardAnswer = CardAnswer.Refused(CardRefusal.Declined);
        await Pay(ticket);
        // against what it said, the gateway lets the first Pix be paid
        gateway.Set("pay_1", PaymentState.Paid);

        await Settler.HandleAsync(new SettlePaymentCommand("pay_1"), CancellationToken.None);
        Assert.Equal((SiteOrderStatus.Paid, PaymentMethod.Pix, "pay_1"), (orders.Only.Status, orders.Only.Method, orders.Only.Charge!.Id));

        gateway.Set("pay_1", PaymentState.Returned);
        await Settler.HandleAsync(new SettlePaymentCommand("pay_1"), CancellationToken.None);
        Assert.Equal(SiteOrderStatus.Refunded, orders.Only.Status);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("card_t/com espaço", 1)]
    [InlineData("<script>alert(1)</script>", 1)]
    [InlineData(Token, 0)]
    [InlineData(Token, 4)]
    public async Task What_is_not_a_token_or_months_the_site_does_not_offer_is_refused_before_anything(string? token, int installments)
    {
        var ticket = (await Place(Good)).Value.Ticket;

        Refused.With(await Pay(ticket, token, installments), "order.card.invalid", ErrorKind.Validation);
        Refused.With(await Pay(ticket, new string('a', 201)), "order.card.invalid", ErrorKind.Validation);
        Assert.Equal((0, 0), (gateway.Cards.Count, orders.Only.CardAttempts));
    }

    [Fact]
    public async Task Without_the_ticket_of_the_order_or_the_terms_of_the_card_nothing_is_charged()
    {
        var ticket = (await Place(Good)).Value.Ticket;

        Refused.With(await Pay("ticket-de-outro"), "order.not_found", ErrorKind.NotFound);
        gateway.Card = null;
        Refused.With(await Pay(ticket), "order.card.off", ErrorKind.Unavailable);
        Assert.Empty(gateway.Cards);
    }

    [Fact]
    public void What_may_end_up_in_a_log_carries_neither_the_token_nor_the_ticket_nor_the_address()
    {
        var written = $"{new PayByCardCommand("ticket-do-pedido", Token, 2, Address)} {new CardPayment(Token, 2, Address)}";

        Assert.DoesNotContain(Token, written, StringComparison.Ordinal);
        Assert.DoesNotContain("ticket-do-pedido", written, StringComparison.Ordinal);
        Assert.DoesNotContain(Address, written, StringComparison.Ordinal);
    }

    private readonly FakePaidTwiceAlarm alarm = new();

    private SettlePayment Settler => new(orders, gateway, new PaidOrder(Door, mails), new FakeUnitOfWork(journal), alarm, clock);

    private EntryDoor Door => new(new FakeSiteEntryStore(orders), new BoughtCompanies(journal), new FakeAuditTrail(journal), mails, new FakeMailDesk(), clock);

    private LastCharge Last => new(orders, gateway, Settler, clock);

    private NextCharge Next => new(gateway, Last, new FakeBoletoCeiling(), mails);

    private Task<Result<SiteOrderView>> Place(PlaceSiteOrderCommand command) =>
        new PlaceSiteOrder(orders, tickets, gateway, new SiteKeys(new FakeTenantStore(journal), new FakePortalAddresses()), Next, clock).HandleAsync(command, CancellationToken.None);

    private Task<Result<SiteOrderView>> Pay(string ticket, string? token = Token, int installments = 1) =>
        new PayByCard(orders, tickets, gateway, Last, orders, ceiling)
            .HandleAsync(new PayByCardCommand(ticket, token, installments, Address), CancellationToken.None);

    private Task<Result<SiteOrderView>> Change(string ticket, string method) =>
        new ChangePaymentMethod(orders, tickets, gateway, Last, Next).HandleAsync(new ChangePaymentMethodCommand(ticket, method), CancellationToken.None);

    private Task<Result<SiteOrderView>> Find(string ticket, bool check) =>
        new GetSiteOrder(orders, tickets, Last).HandleAsync(new GetSiteOrderQuery(ticket, check), CancellationToken.None);
}
