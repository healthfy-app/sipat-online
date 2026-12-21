namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The ceiling of the partner applications for the whole site: a few an hour, far above what a reseller program receives and
/// far below what fills the operation's mailbox. The route's own limit already holds each address back.
/// </summary>
public sealed class PartnerApplicationOptions
{
    public const string SectionName = "SipatOnline:PartnerApplications";

    /// <summary>How many applications the site takes in each stretch.</summary>
    public int Ceiling { get; set; } = 10;

    /// <summary>How long each stretch lasts.</summary>
    public TimeSpan CeilingEvery { get; set; } = TimeSpan.FromHours(1);
}
