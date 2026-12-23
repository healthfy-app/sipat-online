namespace SipatOnline.Learning.Application.Subjects;

/// <param name="Add">The assuntos the videos enter.</param>
/// <param name="Remove">The assuntos they leave.</param>
public sealed record ChangeVideosSubjectsCommand(IReadOnlyList<Guid>? VideoIds, IReadOnlyList<Guid>? Add, IReadOnlyList<Guid>? Remove);
