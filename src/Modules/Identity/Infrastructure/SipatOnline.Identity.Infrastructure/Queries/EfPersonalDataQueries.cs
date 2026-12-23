using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Contracts;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>
/// Everything the platform keeps about someone: the record, which is kept here, and what each other module has of the
/// person, which it tells by its contracts.
/// </summary>
public sealed class EfPersonalDataQueries(PlatformDbContext db, IPersonWritings writings, IPeopleProgress progress) : IPersonalDataQueries
{
    public async Task<PersonalData?> OfAsync(Guid userId, DateTimeOffset generatedAt, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().Where(item => item.Id == userId).Select(item => new
        {
            item.DisplayName,
            item.EmployeeIdentifier,
            item.RegistrationNumber,
            item.Email,
            item.Phone,
            item.CreatedAt,
            item.TenantId,
            item.UnitId,
            item.SectorId
        }).SingleOrDefaultAsync(cancellationToken);
        if (user is null) return null;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == user.TenantId).Select(item => item.Name)
            .SingleOrDefaultAsync(cancellationToken);
        var unit = await db.CompanyUnits.AsNoTracking().Where(item => item.Id == user.UnitId).Select(item => item.Name).SingleOrDefaultAsync(cancellationToken);
        var sector = await db.CompanySectors.AsNoTracking().Where(item => item.Id == user.SectorId).Select(item => item.Name)
            .SingleOrDefaultAsync(cancellationToken);
        var coordinates = await (from item in db.UnitCoordinators.AsNoTracking()
                                 join place in db.CompanyUnits.AsNoTracking() on item.UnitId equals place.Id
                                 where item.UserId == userId
                                 orderby place.Name
                                 select place.Name).ToListAsync(cancellationToken);
        var hasPicture = await db.UserPictures.AsNoTracking().AnyAsync(item => item.UserId == userId, cancellationToken);
        var said = await writings.OfAsync(userId, cancellationToken);
        var trainings = await progress.OfPersonAsync(userId, cancellationToken);
        return new PersonalData(
            generatedAt,
            company,
            new PersonalRegistration(user.DisplayName, user.EmployeeIdentifier, user.RegistrationNumber, user.Email, user.Phone, unit, sector,
                user.CreatedAt, coordinates.Count == 0 ? null : coordinates),
            hasPicture,
            said.ChatNoticeAcceptedAt,
            new PersonalTrainings(trainings.Videos, trainings.Games, trainings.Certificates),
            said.InChat.Select(item => new PersonalMessage(item.SentAt, item.Body, item.Removed)).ToArray(),
            said.OnVideos.Select(item => new PersonalComment(item.SentAt, item.VideoTitle, item.Body, item.Removed)).ToArray(),
            new PersonalLikes(said.Likes, said.OnLikes.Select(item => new PersonalLikeComment(item.WrittenAt, item.Body)).ToArray()),
            said.InHelp.Select(item => new PersonalHelp(item.SentAt, item.Subject, item.Body)).ToArray());
    }
}
