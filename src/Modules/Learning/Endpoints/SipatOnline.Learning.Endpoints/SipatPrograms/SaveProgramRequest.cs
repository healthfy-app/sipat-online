using SipatOnline.Learning.Application.SipatPrograms;
using SipatOnline.Learning.Endpoints.Programs;

namespace SipatOnline.Learning.Endpoints.SipatPrograms;

public sealed record SaveProgramRequest(string? Title, IReadOnlyList<ProgramDayDto>? Days)
{
    /// <summary>A ready program says which games a day has, not where each one opens.</summary>
    internal SipatProgramDraft ToDraft() => new(Title, Days.FromDays()?.Select(day => day with { GamePlaces = null }).ToArray());
}
