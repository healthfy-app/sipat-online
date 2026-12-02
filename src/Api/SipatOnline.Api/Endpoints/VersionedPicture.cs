namespace SipatOnline.Api.Endpoints;

/// <summary>
/// A picture whose address carries its version (<c>?v=</c>, a new picture comes with a new one): the browser keeps it
/// for good, so it does not travel again on every visit. Asked without the version it is answered as always, since
/// that address has to show a new picture the moment it is sent.
/// </summary>
internal static class VersionedPicture
{
    public static IResult File(HttpContext context, string? version, byte[] data, string contentType, bool light = true)
    {
        if (!string.IsNullOrEmpty(version))
        {
            context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        }

        return light ? new LightPicture(data, contentType, LightPicture.CoverWidth) : Results.File(data, contentType);
    }
}
