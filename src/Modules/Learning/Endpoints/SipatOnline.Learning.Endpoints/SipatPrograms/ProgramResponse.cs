using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Endpoints.Programs;

namespace SipatOnline.Learning.Endpoints.SipatPrograms;

public sealed record ProgramResponse(Guid Id, string Title, IReadOnlyList<ProgramDayDto> Days, DateTimeOffset CreatedAt)
{
    public static ProgramResponse From(SipatProgram program) => new(program.Id, program.Title, program.Days.ToDays(), program.CreatedAt);
}
