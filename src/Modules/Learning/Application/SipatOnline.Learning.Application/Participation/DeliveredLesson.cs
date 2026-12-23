using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A video of a delivered day, and what the participant watched of it.</summary>
/// <param name="Reference">What it plays (<see cref="LessonReference"/>).</param>
/// <param name="PictureUpdatedAt">When the picture we keep of the video last changed; null without one.</param>
/// <param name="Progress">Null when they have not opened it yet.</param>
public sealed record DeliveredLesson(
    Guid Id,
    string Title,
    string? Description,
    int Position,
    long DurationMilliseconds,
    string? SectionTitle,
    bool IsBonus,
    string Reference,
    DateTimeOffset? PictureUpdatedAt,
    LearningProgress? Progress);
