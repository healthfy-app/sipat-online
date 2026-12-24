using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>
/// The door of the login page: the way in of who opens the company's address with no access and no key. Every company has
/// it open until it says otherwise, so little comes of it: it only lets ask. Nobody is ever in by it without a person of the
/// company looking, not even who is on the HR list, and how many may ask is held for each address and for the whole line.
/// </summary>
public static class SignupDoor
{
    public const string Name = "Tela de login";

    private const int FewestWaiting = 200;
    private const int MostWaiting = 3_000;
    private const int WaitingOfUnlimited = 1_000;

    /// <summary>How many may be waiting by the door at the same time: the people the company bought, within what someone can look at.</summary>
    public static int WaitingLimit(int? maxPeople) => Math.Clamp(maxPeople ?? WaitingOfUnlimited, FewestWaiting, MostWaiting);

    /// <summary>Where the forms an address sends by the door are counted, this minute.</summary>
    public static MinuteWindow Forms(TenantId tenant, string address, DateTimeOffset now) =>
        MinuteWindow.Of($"signup-door|{tenant.Value:D}|{AddressOwner.Of(address)}", now);
}
