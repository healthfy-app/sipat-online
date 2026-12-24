using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The account, the company and the names of a day or a training, as the help reads them.</summary>
public sealed class EfHelpDirectory(PlatformDbContext db) : IHelpDirectory
{
    public Task<HelpMember?> MemberAsync(Guid user, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(item => item.Id == user).Select(item => new HelpMember(item.TenantId, item.IsActive)).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EnabledAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().AnyAsync(item => item.Id == tenant && item.IsActive && !item.HelpDisabled, cancellationToken);

    /// <summary>A day or a training of another company is not found: the global filter keeps it out.</summary>
    public async Task<string?> PlaceNameAsync(HelpPlace place, CancellationToken cancellationToken)
    {
        if (place.Day is { } dayId)
        {
            var day = await (from item in db.LearningTracks.AsNoTracking()
                             join training in db.SipatEvents.AsNoTracking() on item.SipatEventId equals training.Id
                             where item.Id == dayId
                             select new { Training = training.Title, Day = item.DayTitle ?? item.Title }).SingleOrDefaultAsync(cancellationToken);
            return day is null ? null : HelpPlaceNames.Day(day.Training, day.Day);
        }

        if (place.Training is { } trainingId)
        {
            var title = await db.SipatEvents.AsNoTracking().Where(item => item.Id == trainingId).Select(item => item.Title).SingleOrDefaultAsync(cancellationToken);
            return title is null ? null : HelpPlaceNames.Training(title, place.Learning);
        }

        return place.Name;
    }
}
