using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Puts a game in the assuntos given and in no other.</summary>
public sealed class SetGameSubjects(CatalogAccess access, IGameReads library, ISubjectStore subjects, IGameSubjectStore games, AuditedChange changes)
    : IUseCase<SetGameSubjectsCommand, GameSubjects>
{
    public async Task<Result<GameSubjects>> HandleAsync(SetGameSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await library.FindAsync(command.ModuleId, cancellationToken) is null) return GameErrors.ModuleNotFound;
        var wanted = new GameSubjects(command.ModuleId, [.. (command.SubjectIds ?? []).Distinct()]);
        if (!await subjects.AllExistAsync(wanted.SubjectIds, cancellationToken)) return SubjectErrors.NotListed;
        return await changes.RunAsync(
            async token =>
            {
                await games.SetAsync(wanted, token);
                return Result<GameSubjects>.Success(wanted);
            },
            _ => access.Line("learning.game_module.subjects_changed", "game_module", command.ModuleId),
            cancellationToken);
    }
}
