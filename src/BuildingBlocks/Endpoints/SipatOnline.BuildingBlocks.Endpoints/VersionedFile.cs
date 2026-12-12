using Microsoft.AspNetCore.Http;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// A file whose address carries its version (<c>?v=</c>; a new file comes with a new one): the browser keeps it for good,
/// so it does not travel again on every visit. Asked without the version it is answered as always, since that address
/// has to show a new file the moment it is sent.
/// </summary>
public static class VersionedFile
{
    public const string KeptForGood = "private, max-age=31536000, immutable";

    /// <summary>Lets the browser keep the answer for good when the address carries the version.</summary>
    public static void Cache(HttpContext context, string? version)
    {
        if (!string.IsNullOrEmpty(version)) context.Response.Headers.CacheControl = KeptForGood;
    }
}
