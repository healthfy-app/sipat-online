namespace SipatOnline.DevelopmentData;

/// <summary>A track of a development training, with the lessons it must have.</summary>
public sealed record DevelopmentTrack(
    Guid Id, Guid CompanyId, Guid TrainingId, string Title, string Description, IReadOnlyList<DevelopmentLesson> Lessons);
