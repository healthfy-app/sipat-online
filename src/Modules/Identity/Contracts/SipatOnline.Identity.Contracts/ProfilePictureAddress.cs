using System.Diagnostics.CodeAnalysis;

namespace SipatOnline.Identity.Contracts;

/// <summary>
/// Where the browser asks for someone's picture, wherever their name shows beside it. A new picture has a new address, so
/// the old one can be kept for good.
/// </summary>
public static class ProfilePictureAddress
{
    /// <param name="version">The version of the picture they have; null when they have none, and then there is no address.</param>
    [return: NotNullIfNotNull(nameof(version))]
    public static string? Of(Guid userId, string? version) => version is null ? null : $"/api/profile/picture/{userId:D}?v={version}";
}
