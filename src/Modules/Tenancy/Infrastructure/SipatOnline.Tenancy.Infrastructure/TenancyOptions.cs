namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>The Tenancy module's settings, under <c>SipatOnline:Tenancy</c>.</summary>
public sealed class TenancyOptions
{
    public const string SectionName = "SipatOnline:Tenancy";

    /// <summary>How long an instance trusts the company it found for an address; another instance sees a change after this at most.</summary>
    public TimeSpan HostCacheLifetime { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How many are kept before the ones out of date go: an address made up by whoever scans the subdomains is kept too, as
    /// "none".
    /// </summary>
    public int HostCacheSize { get; set; } = 10_000;

    /// <summary>
    /// How long the operation, or the manager of a partner, works inside a company under the same line of the history: a
    /// working day.
    /// </summary>
    public TimeSpan VisitWindow { get; set; } = TimeSpan.FromHours(8);
}
