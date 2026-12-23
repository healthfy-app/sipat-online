using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A catalog without assuntos and a company without trainings: the lists are empty.</summary>
internal sealed class FakeProgramQueries : IProgramQueries
{
    public Task<IReadOnlyList<SipatWeekInfo>> WeeksAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SipatWeekInfo>>([]);

    public Task<IReadOnlySet<Guid>> CompanyCoursesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());

    public Task<IReadOnlyList<SubjectVideos>> OperationSubjectsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SubjectVideos>>([]);

    public Task<IReadOnlyList<ProgramSummaryRow>> SummariesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProgramSummaryRow>>([]);
}
