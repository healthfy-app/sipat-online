using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs.Weeks;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The company's trainings whoever asks sees, with their audience as they may read it and whether each is theirs to change.</summary>
public sealed class ListProgramSummaries(ProgramAccess access, ICompanyReach companyReach, IProgramQueries queries)
    : IUseCase<ListProgramSummariesQuery, IReadOnlyList<SipatPlanSummary>>
{
    public async Task<Result<IReadOnlyList<SipatPlanSummary>>> HandleAsync(ListProgramSummariesQuery command, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return Result<IReadOnlyList<SipatPlanSummary>>.Failure(company.Error);
        var reach = await companyReach.CurrentAsync(cancellationToken);
        var rows = await queries.SummariesAsync(cancellationToken);
        return Result<IReadOnlyList<SipatPlanSummary>>.Success(rows
            .Select(row => new SipatPlanSummary(row.Id, row.Days, row.Videos, row.CourseId, row.DurationMilliseconds,
                row.HasCover ? row.CoverUpdatedAt?.ToUnixTimeMilliseconds() ?? 0 : null, reach.Read(row.Targets), row.OpensByDay,
                reach.Owns(new TrainingAudience(row.Targets))))
            .ToArray());
    }
}
