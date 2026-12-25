namespace SipatOnline.Api.Hosting.RequestRates;

/// <summary>
/// How many requests each open door takes from one network address in the <see cref="Window"/>, under
/// <c>SipatOnline:RequestRates</c>. They are flood guards, high on purpose: a whole factory asks from behind one address.
/// The sign-in's is <c>SipatOnline:LoginRateLimit:PerAddressPerMinute</c>, beside the limit of each login.
/// </summary>
public sealed class RequestRateOptions
{
    public const string SectionName = "SipatOnline:RequestRates";

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The errors of the browsers.</summary>
    public int ClientErrors { get; set; } = 30;

    /// <summary>The address of a training's link: sent to a group, a whole factory opens it in the same minute.</summary>
    public int TrainingLinks { get; set; } = 3_000;

    /// <summary>One report per page left; a whole factory can share one address, so the limit is wider than the errors'.</summary>
    public int ClientVitals { get; set; } = 600;

    /// <summary>
    /// The signup's are apart from the login's: a whole factory signs up, and then waits, behind one address. What keeps
    /// people out is not here: it is the key, the list and who approves.
    /// </summary>
    public int SignupOpen { get; set; } = 3_000;

    public int SignupRegister { get; set; } = 1_200;

    public int SignupStatus { get; set; } = 15_000;

    /// <summary>The quotes of the public site: one per click, and a few dozen a minute is already a flood.</summary>
    public int Quotes { get; set; } = 30;

    /// <summary>Asking to be a partner makes a partner and an account: a handful a minute from one address is already too many.</summary>
    public int PartnerApplications { get; set; } = 6;

    public int OrderWrites { get; set; } = 30;

    /// <summary>An order's page asks every few seconds while it waits for the payment.</summary>
    public int OrderReads { get; set; } = 300;

    /// <summary>Asaas sends its notices from a few addresses.</summary>
    public int OrderNotices { get; set; } = 600;

    public bool IsValid => Window > TimeSpan.Zero && Limits.All(limit => limit > 0);

    private int[] Limits =>
    [
        ClientErrors, TrainingLinks, ClientVitals, SignupOpen, SignupRegister, SignupStatus, Quotes, PartnerApplications, OrderWrites, OrderReads, OrderNotices
    ];
}
