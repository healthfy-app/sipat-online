using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Endpoints;

/// <summary>
/// The page the address asks for with "offset" and "limit". With neither of them the list answers whole, as it did before it
/// had pages: the screens that still read it so go on working.
/// </summary>
internal static class PageAsked
{
    public static PageRequest? Of(int? offset, int? limit) =>
        offset is null && limit is null ? null : new PageRequest(offset ?? 0, limit ?? PageRequest.MaximumLimit);
}
