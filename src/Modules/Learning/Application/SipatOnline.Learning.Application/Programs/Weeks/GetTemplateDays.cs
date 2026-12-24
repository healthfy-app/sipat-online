using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>The days of a template (a training of the operation, of no company): its Títulos, without dates.</summary>
public sealed class GetTemplateDays(IProgramContents contents, DayBoard board) : IUseCase<TemplateDaysQuery, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(TemplateDaysQuery command, CancellationToken cancellationToken) =>
        await contents.IsTemplateAsync(command.CourseId, cancellationToken)
            ? Result<IReadOnlyList<ProgramDay>>.Success(await board.ReadAsync(command.CourseId, cancellationToken))
            : Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
}
