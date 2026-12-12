using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Payments;

/// <summary>
/// Seals a text with AES-GCM under a key the database does not have. The server's own keys (Data Protection) would not do:
/// they are kept in the same database, and a copy of it would open what it seals.
/// </summary>
public sealed class PaymentVault
{
    private const int KeyBytes = 32;

    private static readonly int NonceBytes = AesGcm.NonceByteSizes.MaxSize;

    private static readonly int TagBytes = AesGcm.TagByteSizes.MaxSize;

    private readonly byte[]? key;

    public PaymentVault(IOptions<PaymentVaultOptions> options)
    {
        var bytes = new byte[KeyBytes];
        if (Convert.TryFromBase64String(options.Value.Key.Trim(), bytes, out var written) && written == KeyBytes) key = bytes;
    }

    public bool IsOn => key is not null;

    public string Seal(string text)
    {
        var plain = Encoding.UTF8.GetBytes(text);
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var tag = new byte[TagBytes];
        var cipher = new byte[plain.Length];
        using var aes = new AesGcm(key ?? throw new InvalidOperationException("There is no key to seal with."), TagBytes);
        aes.Encrypt(nonce, plain, cipher, tag);
        return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
    }

    /// <summary>The text, or null when it was sealed with another key or changed since.</summary>
    public string? Open(string seal)
    {
        if (key is null) return null;
        try
        {
            var bytes = Convert.FromBase64String(seal);
            if (bytes.Length < NonceBytes + TagBytes) return null;
            var plain = new byte[bytes.Length - NonceBytes - TagBytes];
            using var aes = new AesGcm(key, TagBytes);
            aes.Decrypt(bytes.AsSpan(0, NonceBytes), bytes.AsSpan(NonceBytes + TagBytes), bytes.AsSpan(NonceBytes, TagBytes), plain);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception error) when (error is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
