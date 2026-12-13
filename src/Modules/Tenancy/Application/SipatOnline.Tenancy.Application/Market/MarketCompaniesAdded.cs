namespace SipatOnline.Tenancy.Application.Market;

/// <summary>How many went on the map, how many were there already, by name and city, and how many of these gained a figure they lacked.</summary>
public sealed record MarketCompaniesAdded(int Added, int Repeated, int Completed);
