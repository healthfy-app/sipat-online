using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Certificates;

public sealed class EfCertificateFacts(PlatformDbContext db) : ICertificateFacts
{
    public async Task<CertificateFacts> OfAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var given = await db.LearningAssignments.AsNoTracking().OfCompany(tenantId)
            .Where(assignment => assignment.ParticipantId == participantId && assignment.RevokedAt == null)
            .Select(assignment => assignment.TrackId).ToArrayAsync(token);
        var contents = await db.LearningTracks.AsNoTracking().OfCompany(tenantId).Where(track => given.Contains(track.Id))
            .Select(track => new CertifiedContent(
                track.Id, track.SipatEventId, track.CurrentRevisionId, track.Title, track.DayPosition, track.DayDate, track.CoursePosition))
            .ToListAsync(token);
        var revisions = contents.Select(content => content.RevisionId).OfType<Guid>().Distinct().ToArray();
        var lessons = await db.LearningLessons.AsNoTracking().OfCompany(tenantId).Where(lesson => revisions.Contains(lesson.RevisionId))
            .Select(lesson => new CertifiedLesson(lesson.RevisionId, lesson.DurationMilliseconds, lesson.ProviderAssetReference, lesson.IsBonus))
            .ToListAsync(token);
        var trainingIds = contents.Select(content => content.TrainingId).Distinct().ToArray();
        var trainings = await db.SipatEvents.AsNoTracking().OfCompany(tenantId).Where(training => trainingIds.Contains(training.Id))
            .Select(training => new CertifiedTraining(
                training.Id, training.Title, training.StartsAt, training.EndsAt, training.Status == SipatEventStatus.Published))
            .ToListAsync(token);
        var issued = await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId)
            .Where(certificate => certificate.ParticipantId == participantId)
            .Select(certificate => certificate.SnapshotJson).ToListAsync(token);
        return new CertificateFacts(
            await HolderAsync(tenantId, participantId, token), contents, lessons, trainings, [.. issued.Select(CertificateSnapshots.Read)]);
    }

    /// <summary>Only the name and the certificate logo are read: the portal logo and banner are not needed here.</summary>
    private async Task<CertificateHolder> HolderAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var name = await db.Users.AsNoTracking().OfCompany(tenantId).Where(user => user.Id == participantId)
            .Select(user => user.DisplayName).SingleAsync(token);
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.Name, item.Plan, item.CertificateLogoData, item.CertificateLogoContentType, item.CertificateTemplateId })
            .SingleAsync(token);
        var logo = company.CertificateLogoData is not null && company.CertificateLogoContentType is not null
            ? new CertificateLogo(company.CertificateLogoData, company.CertificateLogoContentType)
            : null;
        return new CertificateHolder(tenantId, participantId, name, company.Name, CompanyCapabilities.PlanOf(company.Plan), logo, company.CertificateTemplateId);
    }
}
