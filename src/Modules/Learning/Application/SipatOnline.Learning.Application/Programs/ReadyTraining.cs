using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A training of the operation as a company would take it: whole, each of its Títulos a day, still without dates.</summary>
public sealed record ReadyTraining(Guid CourseId, string Title, long? CoverVersion, IReadOnlyList<ProgramDay> Days, int Videos, long DurationMilliseconds,
    bool OpensByDay = false);
