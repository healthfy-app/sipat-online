using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The training to open in the video editor. Only the operation edits trainings there, so only the operation opens it.</summary>
public sealed class OpenProgramWeek(ICurrentActor actor, ProgramAccess access) : IUseCase<OpenProgramWeekCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(OpenProgramWeekCommand command, CancellationToken cancellationToken)
    {
        if (!actor.IsInRole(PlatformRoles.PlatformOperator)) return Result<Guid>.Failure(ProgramErrors.WeekForbidden);
        var found = await access.FindAsync(command.SipatId, changes: true, cancellationToken);
        return found.IsSuccess ? Result<Guid>.Success(found.Value.CourseId) : Result<Guid>.Failure(found.Error);
    }
}
