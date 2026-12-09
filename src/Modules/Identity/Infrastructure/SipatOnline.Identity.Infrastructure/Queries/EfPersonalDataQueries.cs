using SipatOnline.Engagement.Domain.Help;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Help;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>
/// Everything the platform keeps about someone: the record, the chat, the comments, the likes, the requests for help and
/// how far they went in the trainings. Reads the other modules' tables until each publishes what it keeps of a person.
/// </summary>
public sealed class EfPersonalDataQueries(PlatformDbContext db) : IPersonalDataQueries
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
        var messages = await db.ChatMessages.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new PersonalMessage(item.SentAt, item.Body, item.RemovedAt != null)).ToListAsync(cancellationToken);
        var comments = await db.VideoComments.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new PersonalComment(item.SentAt, item.VideoTitle, item.Body, item.RemovedAt != null)).ToListAsync(cancellationToken);
        var help = (await (from message in db.HelpMessages.AsNoTracking()
                           join request in db.HelpRequests.AsNoTracking() on message.RequestId equals request.Id
                           where message.AuthorId == userId
                           orderby message.Id
                           select new { message.SentAt, request.Subject, message.Body }).ToListAsync(cancellationToken))
            .Select(item => new PersonalHelp(item.SentAt, HelpSubjects.NameOf(item.Subject), item.Body)).ToArray();
        var videos = await db.LearningProgress.AsNoTracking().CountAsync(item => item.ParticipantId == userId, cancellationToken);
        var games = await db.LearningActivityOutcomes.AsNoTracking().CountAsync(item => item.ParticipantId == userId, cancellationToken);
        var certificates = await db.ParticipationCertificates.AsNoTracking().CountAsync(item => item.ParticipantId == userId, cancellationToken);
        return new PersonalData(
            generatedAt,
            company,
            new PersonalRegistration(user.DisplayName, user.EmployeeIdentifier, user.RegistrationNumber, user.Email, user.Phone, unit, sector,
                user.CreatedAt, coordinates.Count == 0 ? null : coordinates),
            await db.UserPictures.AsNoTracking().AnyAsync(item => item.UserId == userId, cancellationToken),
            await db.ChatAcceptances.AsNoTracking().Where(item => item.UserId == userId).Select(item => (DateTimeOffset?)item.AcceptedAt)
                .SingleOrDefaultAsync(cancellationToken),
            new PersonalTrainings(videos, games, certificates),
            messages,
            comments,
            await SipatOnline.Infrastructure.Comments.VideoLikeQueries.OfPersonAsync(db, userId, cancellationToken),
            help);
    }
}
