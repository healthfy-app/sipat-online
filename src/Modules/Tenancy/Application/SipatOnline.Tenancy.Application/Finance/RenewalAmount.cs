namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What a renewal is expected to bring, in the two ways of guessing it: the value paid last time, or the site's table.</summary>
public sealed record RenewalAmount(decimal SameValue, decimal SitePrice);
