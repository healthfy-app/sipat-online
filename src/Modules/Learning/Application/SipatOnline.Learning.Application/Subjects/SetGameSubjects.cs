using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Puts a game in the assuntos given and in no other.</summary>
public sealed class SetGameSubjects(CatalogAccess access, IGameModuleStore library, ISubjectStore subjects, IGameSubjectStore games)
    : IUseCase<SetGameSubjectsCommand, GameSubjects>
{
    public async Task<Result<GameSubjects>> HandleAsync(SetGameSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await library.FindAsync(command.ModuleId, cancellationToken) is null) return GameErrors.ModuleNotFound;
        var wanted = new GameSubjects(command.ModuleId, [.. (command.SubjectIds ?? []).Distinct()]);
        if (!await subjects.AllExistAsync(wanted.SubjectIds, cancellationToken)) return SubjectErrors.NotListed;
        await games.SetAsync(wanted, cancellationToken);
        return Result<GameSubjects>.Success(wanted);
    }
}
