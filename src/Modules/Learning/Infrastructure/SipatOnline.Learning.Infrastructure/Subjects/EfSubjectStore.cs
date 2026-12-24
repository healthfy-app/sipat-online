using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Subjects;

namespace SipatOnline.Learning.Infrastructure.Subjects;

public sealed class EfSubjectStore(PlatformDbContext db) : ISubjectStore
{
    public async Task<IReadOnlyList<VideoSubject>> ListAsync(CancellationToken cancellationToken) =>
        await db.VideoSubjects.AsNoTracking().OrderBy(subject => subject.Name)
            .Select(subject => new VideoSubject(subject.Id, subject.Name)).ToArrayAsync(cancellationToken);

    public async Task<VideoSubject?> HoldNamedAsync(string name, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended('sipat.subject-names', 0))", cancellationToken);
        return await db.VideoSubjects.AsNoTracking().Where(subject => subject.Name.ToLower() == name.ToLower())
            .Select(subject => new VideoSubject(subject.Id, subject.Name)).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> subjectIds, CancellationToken cancellationToken)
    {
        var wanted = subjectIds.Distinct().ToArray();
        return wanted.Length == 0 ||
            await db.VideoSubjects.CountAsync(subject => wanted.Contains(subject.Id), cancellationToken) == wanted.Length;
    }

    public async Task AddAsync(VideoSubject subject, CancellationToken cancellationToken)
    {
        db.VideoSubjects.Add(new VideoSubjectEntity { Id = subject.Id, Name = subject.Name });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<VideoSubject?> DeleteAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        var subject = await db.VideoSubjects.SingleOrDefaultAsync(item => item.Id == subjectId, cancellationToken);
        if (subject is null) return null;
        // the database takes the games out of it by itself; the videos' links have no such rule
        db.VideoSubjectLinks.RemoveRange(await db.VideoSubjectLinks.Where(link => link.SubjectId == subjectId).ToListAsync(cancellationToken));
        db.VideoSubjects.Remove(subject);
        await db.SaveChangesAsync(cancellationToken);
        return new VideoSubject(subject.Id, subject.Name);
    }
}
