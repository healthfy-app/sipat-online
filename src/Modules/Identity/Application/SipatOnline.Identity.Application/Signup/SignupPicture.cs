using System.Security.Cryptography;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The version of a picture: part of its hash, so a new picture gets a new address and no cache shows the old one.</summary>
public static class SignupPicture
{
    public static string Version(byte[] picture) => Convert.ToHexString(SHA256.HashData(picture)).ToLowerInvariant()[..16];
}
