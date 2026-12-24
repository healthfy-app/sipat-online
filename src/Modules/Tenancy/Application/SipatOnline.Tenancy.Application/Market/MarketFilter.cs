using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// Which companies of the market the operation wants to see. Everything left out lets every company through. The people
/// at work are known for few of them: the others come only when <paramref name="PeopleUnknown"/> asks for them too.
/// </summary>
public sealed record MarketFilter(
    MarketSector? Sector = null,
    int? PeopleFrom = null,
    int? PeopleTo = null,
    bool PeopleUnknown = false,
    long? CapitalFrom = null,
    long? CapitalTo = null,
    int? OpenedUntil = null,
    MarketChannel? Channel = null,
    MarketLetters? Letters = null);
