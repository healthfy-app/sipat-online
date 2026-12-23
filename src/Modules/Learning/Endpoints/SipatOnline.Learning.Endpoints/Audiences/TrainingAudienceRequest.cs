using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Learning.Endpoints.Audiences;

public sealed record TrainingAudienceRequest(IReadOnlyList<AudienceTarget>? Targets);
