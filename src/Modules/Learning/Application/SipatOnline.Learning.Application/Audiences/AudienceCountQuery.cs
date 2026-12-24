using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>Groups being chosen, not saved yet, to count how many people they reach.</summary>
public sealed record AudienceCountQuery(IReadOnlyList<AudienceTarget>? Targets);
