using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SipatOnline.Identity.Application.Signup.Links;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>The keys of the links, sealed with the application's own keys.</summary>
public sealed class DataProtectionSignupKeySeal(IDataProtectionProvider protection) : ISignupKeySeal
{
    private IDataProtector Protector => protection.CreateProtector("SipatOnline.Signup.LinkKey");

    public string Seal(string key) => Protector.Protect(key);

    public string? Open(string sealedKey)
    {
        try { return Protector.Unprotect(sealedKey); }
        // the application's keys were lost (a restore without them): the link still answers by its hash
        catch (CryptographicException) { return null; }
    }
}
