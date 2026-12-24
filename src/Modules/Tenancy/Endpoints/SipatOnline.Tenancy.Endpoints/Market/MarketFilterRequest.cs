using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

/// <summary>The filter as it comes in the address; a word it does not know filters nothing.</summary>
public sealed record MarketFilterRequest(
    [FromQuery(Name = "sector")] string? Sector,
    [FromQuery(Name = "peopleFrom")] int? PeopleFrom,
    [FromQuery(Name = "peopleTo")] int? PeopleTo,
    [FromQuery(Name = "peopleUnknown")] bool? PeopleUnknown,
    [FromQuery(Name = "capitalFrom")] long? CapitalFrom,
    [FromQuery(Name = "capitalTo")] long? CapitalTo,
    [FromQuery(Name = "openedUntil")] int? OpenedUntil,
    [FromQuery(Name = "channel")] string? Channel,
    [FromQuery(Name = "letters")] string? Letters)
{
    public MarketFilter Filter() => new(Choice.Of<MarketSector>(Sector), PeopleFrom, PeopleTo, PeopleUnknown ?? false, CapitalFrom, CapitalTo, OpenedUntil,
        Choice.Of<MarketChannel>(Channel), Choice.Of<MarketLetters>(Letters));
}
