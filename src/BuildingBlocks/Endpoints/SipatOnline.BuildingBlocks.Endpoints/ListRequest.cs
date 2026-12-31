using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>How an address asks for a list read a page at a time. Every list behind a number of the app is asked for with these words.</summary>
public sealed record ListRequest(
    [FromQuery(Name = "offset")] int? Offset,
    [FromQuery(Name = "limit")] int? Limit,
    [FromQuery(Name = "search")] string? Search,
    [FromQuery(Name = "sort")] string? Sort,
    [FromQuery(Name = "descending")] bool? Descending)
{
    public ListAsked Asked() => ListAsked.Of(Offset, Limit, Search, Sort, Descending);
}
