using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <param name="KeepLimit">A caller that does not know the limit (an older screen) leaves it as it is.</param>
public sealed record SaveProgramCommand(Guid SipatId, IReadOnlyList<ProgramDay>? Days, DateOnly? EndsOn, bool KeepLimit, bool? OpensByDay);
