using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Weeks;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A catalog without assuntos and a company without trainings: the lists are empty.</summary>
internal sealed class FakeProgramQueries : IProgramQueries
{
    public Task<IReadOnlyList<SipatWeekInfo>> WeeksAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SipatWeekInfo>>([]);

    public Task<IReadOnlyList<SubjectVideos>> OperationSubjectsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SubjectVideos>>([]);

    public Task<IReadOnlyList<SubjectVideos>> OperationSubjectsWithAsync(Guid videoId, CancellationToken cancellationToken) => OperationSubjectsAsync(cancellationToken);

    public Task<IReadOnlyList<ProgramSummaryRow>> SummariesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProgramSummaryRow>>([]);
}
