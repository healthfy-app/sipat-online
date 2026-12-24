namespace SipatOnline.Tenancy.Application.Market;

/// <summary>How the history writes what the operation did to the companies of its map. The line is of no company: none of them is a client.</summary>
public static class MarketAuditActions
{
    /// <summary>What the line is about: a company of the market, by its id, with its name in the detail, since one taken away is no longer there to be read.</summary>
    public const string Subject = "market_company";

    /// <summary>What the line of a list is about: the list has no id, so the line says how many it brought.</summary>
    public const string WholeList = "lista";

    public const string Registered = "market.company.registered";
    public const string ListRegistered = "market.companies.registered";
    public const string EmployeesChanged = "market.company.employees_changed";
    public const string Removed = "market.company.removed";
}
