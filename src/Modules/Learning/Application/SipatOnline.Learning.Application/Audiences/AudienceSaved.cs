namespace SipatOnline.Learning.Application.Audiences;

/// <summary>What was saved, of which company, and what the training was for before: the delivery needs both to know who left.</summary>
public sealed record AudienceSaved(Guid TenantId, AudienceView Saved, TrainingAudience Before);
