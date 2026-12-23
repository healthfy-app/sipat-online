using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Endpoints.Audiences;

public sealed record TrainingAudienceRequest(IReadOnlyList<AudienceTarget>? Targets);
