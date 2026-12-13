namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// What the company registry says of a company, and how many people work there once someone learned it: the activity is
/// its CNAE code, the capital is in whole reais. Each one is empty when it is not known.
/// </summary>
public sealed record MarketFigures(int? Activity = null, long? Capital = null, int? OpenedIn = null, int? Employees = null);
