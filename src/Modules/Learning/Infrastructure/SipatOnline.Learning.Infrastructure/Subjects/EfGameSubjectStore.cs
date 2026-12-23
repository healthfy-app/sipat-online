using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Subjects;

namespace SipatOnline.Learning.Infrastructure.Subjects;

public sealed class EfGameSubjectStore(PlatformDbContext db) : IGameSubjectStore
{
    public async Task<IReadOnlyList<GameSubjects>> ListAsync(CancellationToken cancellationToken) =>
        (await db.GameSubjectLinks.AsNoTracking().ToListAsync(cancellationToken)).GroupBy(link => link.ModuleId)
        .Select(game => new GameSubjects(game.Key, [.. game.Select(link => link.SubjectId)])).ToArray();

    public async Task SetAsync(GameSubjects subjects, CancellationToken cancellationToken)
    {
        var current = await db.GameSubjectLinks.Where(link => link.ModuleId == subjects.ModuleId).ToListAsync(cancellationToken);
        db.GameSubjectLinks.RemoveRange(current.Where(link => !subjects.SubjectIds.Contains(link.SubjectId)));
        db.GameSubjectLinks.AddRange(subjects.SubjectIds.Except(current.Select(link => link.SubjectId))
            .Select(subjectId => new GameSubjectLinkEntity { SubjectId = subjectId, ModuleId = subjects.ModuleId }));
        await db.SaveChangesAsync(cancellationToken);
    }
}
