namespace SipatOnline.Tenancy.Application.Market;

/// <summary>How many went on the map and how many were there already, by name and city.</summary>
public sealed record MarketCompaniesAdded(int Added, int Repeated);
