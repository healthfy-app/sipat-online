using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Endpoints;

/// <summary>
/// The page the address asks for with "offset" and "limit". With neither of them it is the first one, as long as a page may be.
/// </summary>
internal static class PageAsked
{
    public static PageRequest Of(int? offset, int? limit) => new(offset ?? 0, limit ?? PageRequest.MaximumLimit);
}
