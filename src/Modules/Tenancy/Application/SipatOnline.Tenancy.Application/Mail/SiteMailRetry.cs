namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>When an e-mail that failed is tried again: the wait doubles after each try, up to the longest, and after the last try there is none.</summary>
public static class SiteMailRetry
{
    public static DateTimeOffset? Next(int attempts, DeliverSiteMailsCommand rules, DateTimeOffset now)
    {
        if (attempts >= rules.Attempts) return null;
        var doubled = rules.FirstRetry.Ticks * Math.Pow(2, Math.Max(0, attempts - 1));
        return now + TimeSpan.FromTicks((long)Math.Min(doubled, rules.LongestRetry.Ticks));
    }
}
