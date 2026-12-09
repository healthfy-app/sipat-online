namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Seals a link's key for the company to see it again, and opens it.</summary>
public interface ISignupKeySeal
{
    string Seal(string key);

    /// <summary>The key, or null when it can no longer be opened (the application's keys were lost): the link still answers by its hash.</summary>
    string? Open(string sealedKey);
}
