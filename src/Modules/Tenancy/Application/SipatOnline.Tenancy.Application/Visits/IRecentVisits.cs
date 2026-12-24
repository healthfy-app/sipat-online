using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>Who is already written down as being inside each company, for a few hours.</summary>
public interface IRecentVisits
{
    /// <summary>Whether the person was written down inside the company in those hours.</summary>
    bool IsKnown(string visitor, TenantId company);

    /// <summary>The person is known to be inside the company from now on, for those hours: said once the line is kept, never before.</summary>
    void Remember(string visitor, TenantId company);
}
