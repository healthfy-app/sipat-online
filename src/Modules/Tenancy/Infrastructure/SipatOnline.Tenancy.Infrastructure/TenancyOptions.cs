namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>The Tenancy module's settings, under <c>SipatOnline:Tenancy</c>.</summary>
public sealed class TenancyOptions
{
    public const string SectionName = "SipatOnline:Tenancy";

    /// <summary>How long an instance trusts the company it found for an address; another instance sees a change after this at most.</summary>
    public TimeSpan HostCacheLifetime { get; set; } = TimeSpan.FromSeconds(30);
}
