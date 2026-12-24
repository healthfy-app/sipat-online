using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The groups a training is to be for from now on; none is the whole company.</summary>
public sealed record SaveTrainingAudienceCommand(Guid SipatId, IReadOnlyList<AudienceTarget>? Targets);
