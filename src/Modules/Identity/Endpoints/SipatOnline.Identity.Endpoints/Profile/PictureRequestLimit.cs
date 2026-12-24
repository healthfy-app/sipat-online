using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Identity.Endpoints.Profile;

/// <summary>How large a request that brings someone's picture may be: to change one's own, or in the form of who signs up.</summary>
internal static class PictureRequestLimit
{
    /// <summary>The form around the picture, and one a little too heavy, which is refused with the reason and not cut on the way in.</summary>
    private const long Room = 160 * 1024;

    /// <summary>The heaviest picture in base64, 4 characters for every 3 bytes, and the room.</summary>
    public const long Bytes = (JpegPicture.MaximumBytes + 2) / 3 * 4 + Room;
}
