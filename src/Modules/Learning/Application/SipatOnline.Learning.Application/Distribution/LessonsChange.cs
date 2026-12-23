namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The lessons of a day as its videos are now.</summary>
/// <param name="Removed">Out of the day: nobody watched them.</param>
/// <param name="Aside">Out of the day too, but kept with what was watched of them: they are back when their video is.</param>
/// <param name="Places">Every lesson of the day, in order.</param>
public sealed record LessonsChange(IReadOnlyList<Guid> Removed, IReadOnlyList<Guid> Aside, IReadOnlyList<LessonPlace> Places);
