using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The groups marked on a training, as the screens read and send them. None is the whole company.</summary>
public sealed record AudienceView(IReadOnlyList<AudienceTarget> Targets);
