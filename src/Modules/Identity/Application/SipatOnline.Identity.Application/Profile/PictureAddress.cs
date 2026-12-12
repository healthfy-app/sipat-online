namespace SipatOnline.Identity.Application.Profile;

/// <summary>Where the browser asks for someone's picture. A new picture has a new address, so the old one can be kept for good.</summary>
public static class PictureAddress
{
    public static string Of(Guid userId, string version) => $"/api/profile/picture/{userId:D}?v={version}";
}
