using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

public sealed record SaveTemplateDaysCommand(Guid CourseId, IReadOnlyList<ProgramDay>? Days, DateOnly? EndsOn, bool? OpensByDay);
