using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Infrastructure.Reach;

namespace SipatOnline.Learning.Infrastructure.CompanyTrainings;

/// <summary>The trainings of a company, as far as whoever asks reaches (<see cref="TrainingReach"/>).</summary>
public sealed class EfCompanyTrainings(PlatformDbContext db, TrainingReach reach) : ICompanyTrainings
{
    public async Task<CompanyTraining?> OfCourseAsync(Guid companyId, Guid courseId, CancellationToken cancellationToken)
    {
        var seen = await reach.VisibleAsync(
            db.SipatEvents.AsNoTracking().OfCompany(companyId).Where(sipat => sipat.CourseId == courseId), cancellationToken);
        return await seen.SingleOrDefaultAsync(cancellationToken) is { } sipat
            ? new CompanyTraining(sipat.Id, companyId, sipat.Title, sipat.Status.ToString(), sipat.EndsAt,
                await reach.OwnsAsync(companyId, sipat.Id, cancellationToken))
            : null;
    }

    public Task<Guid?> CourseOfAsync(Guid companyId, Guid sipatId, CancellationToken cancellationToken) =>
        db.SipatEvents.AsNoTracking().OfCompany(companyId).Where(sipat => sipat.Id == sipatId)
            .Select(sipat => (Guid?)sipat.CourseId).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsContentAsync(Guid courseId, CancellationToken cancellationToken) =>
        db.SipatEvents.AnyAsync(sipat => sipat.CourseId == courseId, cancellationToken);

    public async Task<bool> HasGameInOthersAsync(Guid companyId, Guid gameId, CancellationToken cancellationToken)
    {
        var uses = await db.SipatEvents.AsNoTracking().OfCompany(companyId).Where(sipat =>
                db.PlatformCourseModuleLinks.Any(link => link.ModuleId == gameId && link.CourseId == sipat.CourseId) ||
                db.PlatformVideoCheckpoints.Any(checkpoint => checkpoint.ModuleId == gameId && checkpoint.CourseId == sipat.CourseId))
            .Select(sipat => sipat.Id).ToListAsync(cancellationToken);
        foreach (var use in uses)
            if (!await reach.OwnsAsync(companyId, use, cancellationToken)) return true;
        return false;
    }
}
