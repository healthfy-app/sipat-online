using Microsoft.AspNetCore.Http;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// A picture whose address carries its version, kept by the browser for good (<see cref="VersionedFile"/>). A light
/// picture goes in WebP to a browser that asks for it (<see cref="LightPicture"/>).
/// </summary>
public static class VersionedPicture
{
    public static IResult File(HttpContext context, string? version, byte[] data, string contentType, bool light = true)
    {
        VersionedFile.Cache(context, version);
        return light ? new LightPicture(data, contentType, LightPicture.CoverWidth) : Results.File(data, contentType);
    }
}
