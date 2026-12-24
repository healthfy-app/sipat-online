using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>What the signup keeps in memory for a short while, and the key to forget it when a link or the door changes.</summary>
internal static class SignupCache
{
    /// <summary>Whether the login page offers a way to sign up, per company.</summary>
    public static object AvailabilityKey(TenantId tenant) => ("signup-available", tenant);
}
