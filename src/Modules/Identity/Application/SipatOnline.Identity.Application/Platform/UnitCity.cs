namespace SipatOnline.Identity.Application.Platform;

/// <summary>The city a unit was left in, null when it was taken off the map.</summary>
public sealed record UnitCity(int? CityCode, string? Contact, string? Address);
