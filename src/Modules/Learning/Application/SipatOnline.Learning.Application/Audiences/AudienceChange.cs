namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The groups a training is to be for from now on; none is the whole company.</summary>
public sealed record AudienceChange(Guid SipatId, IReadOnlyList<AudienceTarget>? Targets);
