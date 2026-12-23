namespace SipatOnline.BuildingBlocks.Application.Pictures;

/// <param name="Settled">False when the original stands in for a conversion still going on, or that failed.</param>
/// <param name="Light">The light picture; null when the original is what to send.</param>
public sealed record LightVersion(bool Settled, byte[]? Light);
