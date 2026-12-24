namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Where Asaas answers and how long things last, under <c>SipatOnline:Asaas</c>. The key is not here: the operation pastes it
/// on its own screen, and it is kept sealed in the database.
/// </summary>
public sealed class AsaasOptions
{
    public const string SectionName = "SipatOnline:Asaas";

    public string ApiUrl { get; set; } = "https://api.asaas.com/v3/";

    /// <summary>Where the keys of the test environment work, and only there.</summary>
    public string TestApiUrl { get; set; } = "https://api-sandbox.asaas.com/v3/";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>The largest thing it sends is the file of a boleto, a page or two: a larger answer is refused.</summary>
    public int LargestAnswerBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>How long a Pix may be paid, at most; after it the buyer asks for a new code on the order's page.</summary>
    public TimeSpan PixLifetime { get; set; } = TimeSpan.FromDays(1);

    /// <summary>For how many days the page that takes the card is offered.</summary>
    public int CardDays { get; set; } = 3;

    /// <summary>
    /// How often the orders are asked about, for how long after their charge ended, and how many each time. Asaas takes 25,000
    /// requests from an account in twelve hours, and a buyer who waits for the page comes first.
    /// </summary>
    public TimeSpan WatchEvery { get; set; } = TimeSpan.FromMinutes(3);

    public TimeSpan WatchWindow { get; set; } = TimeSpan.FromDays(2);

    public int WatchBatch { get; set; } = 50;

    /// <summary>For how many days after it falls due a boleto can still be paid; after them the buyer asks for another on the order's page.</summary>
    public int BoletoGraceDays { get; set; } = 30;

    /// <summary>How many boletos are issued in each stretch of time: by the whole site, and at the request of one address.</summary>
    public int BoletoCeiling { get; set; } = 40;

    public int BoletoCeilingEach { get; set; } = 6;

    public TimeSpan BoletoCeilingEvery { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How many times the line of a new boleto is asked for, and how long apart, while the buyer looks at the button.</summary>
    public int BoletoLineTries { get; set; } = 5;

    public TimeSpan BoletoLineEvery { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How often the boletos are asked about, and for how long after the last day they can be paid: a bank tells a payment
    /// days after it, and nobody stares at the page meanwhile.
    /// </summary>
    public TimeSpan BoletoWatchEvery { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan BoletoWatchWindow { get; set; } = TimeSpan.FromDays(7);

    public bool HasAddresses => IsAddress(ApiUrl) && IsAddress(TestApiUrl);

    public bool HasChargeTerms => Timeout > TimeSpan.Zero && LargestAnswerBytes > 0 && PixLifetime > TimeSpan.Zero && CardDays > 0;

    public bool HasWatch => WatchEvery > TimeSpan.Zero && WatchWindow > TimeSpan.Zero && WatchBatch > 0 &&
        BoletoWatchEvery > TimeSpan.Zero && BoletoWatchWindow > TimeSpan.Zero;

    public bool HasBoletoTerms => BoletoGraceDays >= 0 && BoletoLineTries >= 0 && BoletoLineEvery >= TimeSpan.Zero;

    public bool HasBoletoCeiling => BoletoCeilingEach > 0 && BoletoCeiling >= BoletoCeilingEach && BoletoCeilingEvery > TimeSpan.Zero;

    private static bool IsAddress(string text) => Uri.TryCreate(text, UriKind.Absolute, out var found) && found.Scheme == Uri.UriSchemeHttps;
}
