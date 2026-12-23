using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The certificates in the database: one row per person and training, whatever asks for it (the person or the worker) and
/// however many times at once.
/// </summary>
public sealed class EfCertificateStore(PlatformDbContext db, CertificateCandidates candidates, CertificateTemplates templates,
    TimeProvider clock, CertificateArchiveSignal archiveSignal, ILogger<EfCertificateStore> logger) : ICertificateStore
{
    /// <summary>How many times it tries again when another transaction got in the way.</summary>
    private const int MaximumAttempts = 3;

    private const int MaximumTitle = 200;

    public Task<IReadOnlyList<CertificateCandidate>> CandidatesAsync(Guid tenantId, Guid participantId, CancellationToken token) =>
        candidates.ListAsync(tenantId, participantId, token);

    public Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token) =>
        PendingCertificates.ListAsync(db, clock, limit, token);

    public async Task<Result<ParticipationCertificate>> IssueAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            try
            {
                var current = await candidates.ListAsync(certificate.TenantId, certificate.ParticipantId, token);
                var candidate = current.SingleOrDefault(item => item.Snapshot.SipatEventId == certificate.SipatEventId);
                if (candidate is null || !candidate.IsEligible && !candidate.IsIssued) return CertificateErrors.Changed;
                if (candidate.IsIssued) return Result<ParticipationCertificate>.Success(candidate.Snapshot);
                var issued = await InsertAsync(candidate.Snapshot with { Id = certificate.Id, IssuedAt = certificate.IssuedAt }, token);
                await transaction.CommitAsync(token);
                // the PDF goes to the archive now, not at the archive's next round
                archiveSignal.Notify();
                return Result<ParticipationCertificate>.Success(issued);
            }
            catch (PostgresException failure) when (failure.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
            {
                logger.LogWarning(failure, "Certificate issuance conflict for participant {ParticipantId}, attempt {Attempt}",
                    certificate.ParticipantId, attempt);
            }
        }

        return CertificateErrors.Busy;
    }

    public async Task<ParticipationCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token)
    {
        var entity = await db.ParticipationCertificates.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == certificateId && item.TenantId == tenantId, token);
        if (entity is null || entity.ParticipantId != participantId && !await ReachesAsync(tenantId, entity.ParticipantId, others, token)) return null;
        var certificate = CertificateSnapshots.Read(entity.SnapshotJson);
        return (await templates.OfAsync(tenantId, certificate.TemplateId, token)).On(certificate);
    }

    /// <summary>A certificate goes with the person: whoever reaches them now reads it.</summary>
    private async Task<bool> ReachesAsync(Guid tenantId, Guid holderId, PeopleScope? others, CancellationToken token) =>
        others is not null && (others.IsEveryone ||
            await db.Users.OfCompany(tenantId).Where(user => user.Id == holderId).Within(others).AnyAsync(token));

    /// <summary>The certificate as it was kept: another one, when two requests arrived together and the other got there first.</summary>
    private async Task<ParticipationCertificate> InsertAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        var json = CertificateSnapshots.Write(certificate);
        var title = certificate.EventTitle.Length > MaximumTitle ? certificate.EventTitle[..MaximumTitle] : certificate.EventTitle;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."ParticipationCertificates" ("Id","TenantId","ParticipantId","SipatEventId","SnapshotJson","IssuedAt","EventTitle","IsDemonstration")
            VALUES ({certificate.Id},{certificate.TenantId},{certificate.ParticipantId},{certificate.SipatEventId},{json},{certificate.IssuedAt},{title},{certificate.IsDemonstration})
            ON CONFLICT ("TenantId","ParticipantId","SipatEventId") DO NOTHING
            """, token);
        var kept = await db.ParticipationCertificates.AsNoTracking().SingleAsync(item => item.TenantId == certificate.TenantId &&
            item.ParticipantId == certificate.ParticipantId && item.SipatEventId == certificate.SipatEventId, token);
        return CertificateSnapshots.Read(kept.SnapshotJson);
    }
}
