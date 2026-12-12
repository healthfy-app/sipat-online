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

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>A token lasts five minutes; it is changed this long before its end.</summary>
    public TimeSpan TokenMargin { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long a Pix may be paid; after it the buyer asks for a new code on the order's page.</summary>
    public TimeSpan PixLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How often the orders are asked about, for how long after their Pix ended, and how many each time.</summary>
    public TimeSpan WatchEvery { get; set; } = TimeSpan.FromMinutes(3);

    public TimeSpan WatchWindow { get; set; } = TimeSpan.FromDays(2);

    public int WatchBatch { get; set; } = 200;
}
