using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>What a purchase gives a company.</summary>
/// <param name="Until">The last day it is open; null when it has no term.</param>
/// <param name="People">How many people it takes; null when it has no limit.</param>
public sealed record CompanyTerm(DateOnly? Until, CompanyPlan Plan, int? People)
{
    /// <summary>
    /// This had a renewal never come. While it is exactly what the renewal gave, it is what the company had before it. When
    /// something changed it since, another renewal or the operation by hand, only the renewal's days go, and never to a day
    /// before the one the company had when it came.
    /// </summary>
    public CompanyTerm Without(CompanyTerm given, CompanyTerm before)
    {
        if (this == given) return before;
        if (Until is not { } until) return this;
        var back = until.AddDays(-CompanyAccess.Days);
        return this with { Until = before.Until is { } floor && floor > back ? floor : back };
    }
}
