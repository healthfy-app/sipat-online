namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The account at Asaas that charges for the site, under <c>SipatOnline:Asaas</c>. Without the key or without the notices'
/// token the payments are off. The key and the address go together: a key of the test environment only works there.
/// </summary>
public sealed class AsaasOptions
{
    public const string SectionName = "SipatOnline:Asaas";

    /// <summary>The test environment, until the deploy says otherwise: nobody is charged by mistake.</summary>
    public string BaseUrl { get; set; } = "https://api-sandbox.asaas.com/v3/";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The secret Asaas sends back in each notice (header asaas-access-token), 32 characters or more.</summary>
    public string WebhookToken { get; set; } = string.Empty;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>How many days a charge may be paid in: a Pix or a card by the next day, a boleto with time for the approval.</summary>
    public int DueDays { get; set; } = 1;

    public int BoletoDueDays { get; set; } = 3;

    /// <summary>The due date is a day in Brasília (no daylight saving since 2019).</summary>
    public TimeSpan ClockOffset { get; set; } = TimeSpan.FromHours(-3);

    public bool IsOn => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(WebhookToken);

    public bool IsTest => BaseUrl.Contains("sandbox", StringComparison.OrdinalIgnoreCase);
}
