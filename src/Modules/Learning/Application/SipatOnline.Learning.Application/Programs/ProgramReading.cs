using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a training whoever asks sees, as their plan has them.</summary>
public sealed class ProgramReading(ProgramAccess access, IProgramDays programDays, ProgramRules rules)
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> GetAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: false, cancellationToken);
        if (!found.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(found.Error);
        return Result<IReadOnlyList<ProgramDay>>.Success(
            await rules.InPlanAsync(await programDays.ReadAsync(found.Value.CourseId, cancellationToken), cancellationToken));
    }
}
