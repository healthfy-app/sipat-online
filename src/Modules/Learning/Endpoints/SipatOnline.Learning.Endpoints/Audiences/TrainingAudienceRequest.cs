using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Endpoints.Audiences;

public sealed record TrainingAudienceRequest(IReadOnlyList<AudienceTarget>? Targets);
