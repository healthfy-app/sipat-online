namespace SipatOnline.Learning.Application.Dubs;

/// <summary>How the dub sounds.</summary>
/// <param name="MaximumSpeed">The most a spoken sentence is sped up to fit the time of the original one.</param>
public sealed record DubSettings(double MaximumSpeed);
