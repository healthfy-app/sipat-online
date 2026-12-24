using System.Security.Cryptography;

namespace SipatOnline.Identity.Domain.Profile;

/// <summary>The version of a picture: part of its hash, so a new picture gets a new address and no cache shows the old one.</summary>
public static class PictureVersion
{
    /// <summary>How much of the hash names it.</summary>
    public const int Length = 16;

    public static string Of(byte[] picture) => Convert.ToHexString(SHA256.HashData(picture)).ToLowerInvariant()[..Length];
}
