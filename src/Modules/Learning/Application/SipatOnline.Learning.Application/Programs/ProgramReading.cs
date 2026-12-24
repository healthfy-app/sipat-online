using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a training whoever asks sees, as their plan has them.</summary>
public sealed class ProgramReading(ProgramAccess access, DayBoard board, ProgramRules rules)
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> GetAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var kept = await KeptAsync(sipatId, cancellationToken);
        return kept.IsSuccess ? Result<IReadOnlyList<ProgramDay>>.Success(await rules.InPlanAsync(kept.Value, cancellationToken)) : kept;
    }

    /// <summary>The same days as they are kept, with the games a plan without them hides: for a copy, never for a screen.</summary>
    public async Task<Result<IReadOnlyList<ProgramDay>>> KeptAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(sipatId, changes: false, cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<ProgramDay>>.Success(await board.ReadAsync(found.Value.CourseId, cancellationToken))
            : Result<IReadOnlyList<ProgramDay>>.Failure(found.Error);
    }
}
