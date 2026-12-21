namespace SipatOnline.Learning.Application.Audiences;

/// <summary>What was saved, and what the training was for before: the delivery needs both to know who left.</summary>
public sealed record AudienceSaved(AudienceView Saved, TrainingAudience Before);
