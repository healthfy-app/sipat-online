namespace SipatOnline.BuildingBlocks.Application;

/// <summary>What the operation's map says of a place besides its city: how to reach it and its street address.</summary>
public static class PlaceText
{
    public const int ContactLength = 200;
    public const int AddressLength = 300;

    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    public static bool Fits(string? contact, string? address) => !(contact?.Length > ContactLength || address?.Length > AddressLength);
}
