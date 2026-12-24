using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A page of the orders of the site, the newest first, for the operation.</summary>
public sealed record ReadSiteOrderPageQuery(SiteOrderFilter Filter, PageRequest Page);
