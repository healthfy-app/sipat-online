namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record CreateLearningLessonRequest(
    string? Title,
    string? Description,
    string? ProviderAssetReference,
    long DurationMilliseconds);
