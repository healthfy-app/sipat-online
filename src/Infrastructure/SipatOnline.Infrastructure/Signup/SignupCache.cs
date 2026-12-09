namespace SipatOnline.Infrastructure.Signup;

/// <summary>What the signup keeps in memory for a short while, and the key to forget it when a link or the door changes.</summary>
public static class SignupCache
{
    /// <summary>Whether the login page offers a way to sign up, per company.</summary>
    public static object AvailabilityKey(Guid tenant) => ("signup-available", tenant);
}
