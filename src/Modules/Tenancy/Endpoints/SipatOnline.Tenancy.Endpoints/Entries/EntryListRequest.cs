using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Domain.Entries;

namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>
/// Which page of the entries the address asks for, and of which ones: "Pending", "Settled" or "Closed", what was typed, one
/// company and, of a number of the top, "Ready", "Due" or "Late".
/// </summary>
public sealed record EntryListRequest(
    [FromQuery(Name = "offset")] int? Offset,
    [FromQuery(Name = "limit")] int? Limit,
    [FromQuery(Name = "group")] string? Group,
    [FromQuery(Name = "search")] string? Search,
    [FromQuery(Name = "companyId")] Guid? CompanyId,
    [FromQuery(Name = "figure")] string? Figure)
{
    public PageRequest Page() => PageAsked.Of(Offset, Limit);

    public EntryFilter Filter() => new(Choice.Of<EntryGroup>(Group), Search, CompanyId, Choice.Of<EntryFigure>(Figure));
}
