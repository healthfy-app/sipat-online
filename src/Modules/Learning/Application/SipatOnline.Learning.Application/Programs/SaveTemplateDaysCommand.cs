using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

public sealed record SaveTemplateDaysCommand(Guid CourseId, IReadOnlyList<ProgramDay>? Days, DateOnly? EndsOn, bool? OpensByDay);
