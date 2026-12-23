namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What people did in a day, for a change to lose none of it.</summary>
/// <param name="Watched">The lessons about to leave the day that someone watched.</param>
/// <param name="Answered">The games someone answered, by their id in the day.</param>
/// <param name="Aside">The lessons earlier changes took out with what was watched of them.</param>
public sealed record DayWork(IReadOnlySet<Guid> Watched, IReadOnlyCollection<string> Answered, IReadOnlyList<PublishedLesson> Aside);
