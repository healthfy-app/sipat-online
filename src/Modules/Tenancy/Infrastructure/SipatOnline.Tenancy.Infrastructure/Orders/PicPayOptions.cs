namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Where PicPay answers and how long things last, under <c>SipatOnline:PicPay</c>. The credentials are not here: the operation
/// types them on its own screen, and they are kept sealed in the database.
/// </summary>
public sealed class PicPayOptions
{
    public const string SectionName = "SipatOnline:PicPay";

    public string SignInUrl { get; set; } = "https://ecommerce-api.svcp.picpay.com/oauth2/token";

    /// <summary>The documentation only writes the path of the test environment; this is the one of PicPay's own Magento module.</summary>
    public string ApiUrl { get; set; } = "https://ecommerce-api.svcp.picpay.com/api/v1/";

    public string TestSignInUrl { get; set; } = "https://ecommerce-api.svcp.ppay.me/oauth2/token";

    public string TestApiUrl { get; set; } = "https://ecommerce-api.svcp.ppay.me/sandbox/v1/";

    /// <summary>The boletos are a product apart, with credentials and an address of their own, and no test environment.</summary>
    public string BoletoSignInUrl { get; set; } = "https://api.picpay.com/oauth2/token";

    public string BoletoApiUrl { get; set; } = "https://api.picpay.com/api/v1/bank-slip-platform/";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>A token lasts five minutes; it is changed this long before its end.</summary>
    public TimeSpan TokenMargin { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long a Pix may be paid; after it the buyer asks for a new code on the order's page.</summary>
    public TimeSpan PixLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// The calls that may come between the moment an order starts to wait for a card and the moment PicPay is known to have
    /// it or not: the sign-in, a Pix taken back, the card itself and the charge read again.
    /// </summary>
    public const int CallsOfACard = 4;

    /// <summary>
    /// How long an order waits for the answer of a card that was sent, past <see cref="CallsOfACard"/> times
    /// <see cref="Timeout"/>: PicPay undoes by itself an authorization it could not finish. Nothing else is charged for the
    /// order in the meantime.
    /// </summary>
    public TimeSpan CardHold { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>What the statement of the card shows for the purchase.</summary>
    public string CardStatement { get; set; } = "SIPAT ONLINE";

    /// <summary>
    /// How many cards are sent to PicPay in each stretch of time: by the whole site, and from one address, which gets less so
    /// that it alone cannot use up the site's. An order has its own limit.
    /// </summary>
    public int CardCeiling { get; set; } = 30;

    public int CardCeilingEach { get; set; } = 8;

    public TimeSpan CardCeilingEvery { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How often the orders are asked about, for how long after their Pix ended, and how many each time.</summary>
    public TimeSpan WatchEvery { get; set; } = TimeSpan.FromMinutes(3);

    public TimeSpan WatchWindow { get; set; } = TimeSpan.FromDays(2);

    public int WatchBatch { get; set; } = 200;

    /// <summary>For how many days after it falls due a boleto can still be paid; after them the buyer asks for another on the order's page.</summary>
    public int BoletoGraceDays { get; set; } = 30;

    /// <summary>How many boletos are issued in each stretch of time: by the whole site, and at the request of one address.</summary>
    public int BoletoCeiling { get; set; } = 40;

    public int BoletoCeilingEach { get; set; } = 6;

    public TimeSpan BoletoCeilingEvery { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// For how long a boleto is remembered: as long as one may be paid, since one that never reached its order has to be
    /// taken back whenever the buyer pays in another way.
    /// </summary>
    public TimeSpan BoletoRemembered { get; set; } = TimeSpan.FromDays(45);

    /// <summary>How long an order takes, at most, to keep a boleto that came with its line.</summary>
    public TimeSpan BoletoKeeping { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How many days back a boleto whose answer was lost is looked for before another is issued.</summary>
    public int BoletoLookBackDays { get; set; } = 7;

    /// <summary>
    /// How many times a boleto that came without its line is read again, and how long apart, while the buyer looks at the
    /// button: the bank may take a moment to register it.
    /// </summary>
    public int BoletoLineTries { get; set; } = 6;

    public TimeSpan BoletoLineEvery { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How often the boletos are asked about, and for how long after the last day they can be paid: a bank tells a payment
    /// days after it, and nobody stares at the page meanwhile.
    /// </summary>
    public TimeSpan BoletoWatchEvery { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan BoletoWatchWindow { get; set; } = TimeSpan.FromDays(7);
}
