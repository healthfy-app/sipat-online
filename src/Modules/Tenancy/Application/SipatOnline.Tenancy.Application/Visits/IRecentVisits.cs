using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>Who is already known to be inside each company, for a few hours.</summary>
public interface IRecentVisits
{
    /// <summary>Whether this is the person's first request inside the company in those hours; from now on it is not.</summary>
    bool IsFirst(string visitor, TenantId company);
}
