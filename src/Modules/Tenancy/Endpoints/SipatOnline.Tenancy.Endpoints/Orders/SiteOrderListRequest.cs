using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>Which page of the site's orders the address asks for, and of which ones: what was typed, a status and the year of the sale.</summary>
public sealed record SiteOrderListRequest(
    [FromQuery(Name = "offset")] int? Offset,
    [FromQuery(Name = "limit")] int? Limit,
    [FromQuery(Name = "search")] string? Search,
    [FromQuery(Name = "status")] string? Status,
    [FromQuery(Name = "year")] int? Year)
{
    /// <summary>The platform was born after the first of them; a year out of these filters nothing, as a word nobody knows.</summary>
    private const int FirstYear = 2020, LastYear = 2100;

    public PageRequest? Page() => PageAsked.Of(Offset, Limit);

    public SiteOrderFilter Filter() => new(Search, Choice.Of<SiteOrderStatus>(Status), Year is >= FirstYear and <= LastYear ? Year : null);
}
