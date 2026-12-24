using System.Security.Cryptography;
using System.Text;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>Where the attempts of someone in one minute are counted: a key that does not say who they are, and when the minute began.</summary>
public readonly record struct MinuteWindow(string Key, DateTimeOffset Minute)
{
    /// <param name="who">What tells this count from the others; only its hash is kept.</param>
    public static MinuteWindow Of(string who, DateTimeOffset now)
    {
        var utc = now.UtcDateTime;
        return new MinuteWindow(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(who))),
            new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, TimeSpan.Zero));
    }
}
