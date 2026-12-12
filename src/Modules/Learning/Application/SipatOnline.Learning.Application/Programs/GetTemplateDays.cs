using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a template (a training of the operation, of no company): its Títulos, without dates.</summary>
public sealed class GetTemplateDays(IProgramContents contents, IProgramDays programDays) : IUseCase<TemplateDaysQuery, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(TemplateDaysQuery command, CancellationToken cancellationToken) =>
        await contents.IsTemplateAsync(command.CourseId, cancellationToken)
            ? Result<IReadOnlyList<ProgramDay>>.Success(await programDays.ReadAsync(command.CourseId, cancellationToken))
            : Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
}
