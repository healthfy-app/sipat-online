namespace SipatOnline.Learning.Application.Tracks;

public sealed record LearningDraftLesson(
    Guid Id,
    string Title,
    string? Description,
    string ProviderAssetReference,
    int Position,
    long DurationMilliseconds);
