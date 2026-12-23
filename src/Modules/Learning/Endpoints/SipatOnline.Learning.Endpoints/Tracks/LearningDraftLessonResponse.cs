namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningDraftLessonResponse(
    Guid Id,
    string Title,
    string? Description,
    string ProviderAssetReference,
    int Position,
    long DurationMilliseconds);
