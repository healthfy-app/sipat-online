using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The certificate a participant has, or would have now, of each training of theirs. Everything is read once, not once per
/// day; what a training gives is decided by <see cref="CertificateRules"/>.
/// </summary>
public sealed class CertificateCandidates(ICertificateFacts facts, IDeliveredDays delivered, CertificateSettings settings)
{
    public async Task<IReadOnlyList<CertificateCandidate>> ListAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var known = await facts.OfAsync(tenantId, participantId, token);
        var days = (await delivered.ListAsync(new TenantId(tenantId), participantId, TrainingFreeze.None, token))
            .GroupBy(day => day.TrackId)
            .ToDictionary(group => group.Key, group => group.First());
        var trainings = known.Trainings.ToDictionary(training => training.Id);
        var lessons = known.Lessons.ToLookup(lesson => lesson.RevisionId);

        var result = new List<CertificateCandidate>();
        foreach (var contents in known.Contents.GroupBy(content => content.TrainingId))
        {
            var training = trainings[contents.Key];
            var issued = known.Issued.SingleOrDefault(certificate => certificate.SipatEventId == training.Id);
            if (CertificateRules.HasNothingToCertify(issued is not null, training.IsPublished)) continue;
            var summary = CertifiedContents.Of([.. contents], lessons, days, settings.IsDemonstration);
            result.Add(new CertificateCandidate(issued ?? known.Holder.Certificate(training, summary), summary.Total, summary.Completed,
                CertificateRules.IsEligible(summary.Total, summary.Completed, summary.DurationMilliseconds, training.IsPublished)));
        }

        // the ones of a training that is not theirs any more stay with them
        var listed = result.Select(candidate => candidate.Snapshot.SipatEventId).ToHashSet();
        result.AddRange(known.Issued.Where(certificate => !listed.Contains(certificate.SipatEventId))
            .Select(certificate => new CertificateCandidate(certificate, 0, 0, false)));
        return result;
    }
}
