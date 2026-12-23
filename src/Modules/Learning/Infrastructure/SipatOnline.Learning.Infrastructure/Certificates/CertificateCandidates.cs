using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The certificate a participant has, or would have now, of each training of theirs. Everything is read once, not once per
/// day; what a training gives is decided by <see cref="CertificateRules"/>.
/// </summary>
public sealed class CertificateCandidates(PlatformDbContext db, ILearningStore learning, IHostEnvironment environment)
{
    public async Task<IReadOnlyList<CertificateCandidate>> ListAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var assignments = await db.LearningAssignments.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId && item.RevokedAt == null)
            .Select(item => item.TrackId).ToArrayAsync(token);
        var tracks = await db.LearningTracks.AsNoTracking()
            .OfCompany(tenantId).Where(item => assignments.Contains(item.Id)).ToListAsync(token);
        var issued = await db.ParticipationCertificates.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId).ToListAsync(token);
        var holder = await HolderAsync(tenantId, participantId, token);
        var experiences = (await learning.ListAssignedExperiencesAsync(new TenantId(tenantId), participantId, TrainingFreeze.None, token))
            .GroupBy(item => item.Track.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var lessons = await LessonsAsync(tenantId, tracks, token);
        var sipatIds = tracks.Select(item => item.SipatEventId).Distinct().ToArray();
        var sipats = await db.SipatEvents.AsNoTracking()
            .OfCompany(tenantId).Where(item => sipatIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, token);

        var result = new List<CertificateCandidate>();
        foreach (var contents in tracks.GroupBy(item => item.SipatEventId))
        {
            var sipat = sipats[contents.Key];
            var existing = issued.SingleOrDefault(item => item.SipatEventId == sipat.Id);
            var published = sipat.Status == SipatEventStatus.Published;
            if (CertificateRules.HasNothingToCertify(existing is not null, published)) continue;
            var summary = Summary([.. contents], experiences, lessons);
            var certificate = existing is null ? holder.Certificate(sipat, summary) : CertificateSnapshots.Read(existing.SnapshotJson);
            result.Add(new CertificateCandidate(certificate, summary.Total, summary.Completed,
                CertificateRules.IsEligible(summary.Total, summary.Completed, summary.DurationMilliseconds, published)));
        }

        // the ones of a training that is not theirs any more stay with them
        foreach (var historical in issued.Where(item => result.All(candidate => candidate.Snapshot.SipatEventId != item.SipatEventId)))
            result.Add(new CertificateCandidate(CertificateSnapshots.Read(historical.SnapshotJson), 0, 0, false));
        return result;
    }

    /// <summary>
    /// Who the certificate is for, and what the company puts on it. Only the name and the certificate logo are read: the
    /// portal logo and banner are not needed here. Every plan gets the standard certificate; the company's logo on it (the
    /// personalized certificate) is Ouro and above.
    /// </summary>
    private async Task<CertificateHolder> HolderAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var user = await db.Users.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == participantId, token);
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.Name, item.Plan, item.CertificateLogoData, item.CertificateLogoContentType, item.CertificateTemplateId })
            .SingleAsync(token);
        var personalized = CompanyCapabilities.Of(company.Plan).CustomCertificate;
        var logo = personalized && company.CertificateLogoData is not null && company.CertificateLogoContentType is not null
            ? new CertificateLogo(company.CertificateLogoData, company.CertificateLogoContentType)
            : null;
        return new CertificateHolder(tenantId, participantId, user.DisplayName, company.Name, logo, personalized ? company.CertificateTemplateId : null);
    }

    private async Task<ILookup<Guid, CertifiedLesson>> LessonsAsync(Guid tenantId, IReadOnlyList<LearningTrackEntity> tracks, CancellationToken token)
    {
        var revisionIds = tracks.Where(item => item.CurrentRevisionId is not null)
            .Select(item => item.CurrentRevisionId!.Value).Distinct().ToArray();
        return (await db.LearningLessons.AsNoTracking()
                .OfCompany(tenantId).Where(item => revisionIds.Contains(item.RevisionId))
                .Select(item => new CertifiedLesson(item.RevisionId, item.DurationMilliseconds, item.ProviderAssetReference, item.IsBonus))
                .ToListAsync(token))
            .ToLookup(item => item.RevisionId);
    }

    private CertifiedContents Summary(IReadOnlyList<LearningTrackEntity> contents, IReadOnlyDictionary<Guid, LearningExperience> experiences,
        ILookup<Guid, CertifiedLesson> lessons)
    {
        var completed = 0;
        long duration = 0;
        var demonstration = environment.IsDevelopment();
        foreach (var track in contents)
        {
            var videos = track.CurrentRevisionId is Guid revisionId ? lessons[revisionId].ToArray() : [];
            duration += CertificateRules.Duration(videos.Select(item => (item.IsBonus, item.DurationMilliseconds)));
            demonstration |= CertificateRules.IsDemonstration(videos.Select(item => item.ProviderAssetReference));
            var watched = experiences.GetValueOrDefault(track.Id)?.Lessons.Select(item => (item.IsBonus, item.IsCompleted)) ?? [];
            if (CertificateRules.IsDone(watched)) completed++;
        }

        return new CertifiedContents(contents.Count, completed, duration, demonstration,
            string.Join(";", contents.Select(track => $"{track.Id:D}:{track.CurrentRevisionId:D}").Order()),
            CertificateRules.Contents(contents.Select(item => (item.DayPosition, item.DayDate, item.CoursePosition, item.Title))));
    }
}
