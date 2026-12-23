using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The certificates in the database: one row per person and training, whatever asks for it (the person or the worker) and
/// however many times at once.
/// </summary>
public sealed class EfCertificateStore(PlatformDbContext db, TimeProvider clock, ILogger<EfCertificateStore> logger) : ICertificateStore
{
    /// <summary>How many times it tries again when another transaction got in the way.</summary>
    private const int MaximumAttempts = 3;

    private const int MaximumTitle = 200;

    public async Task<Result<ParticipationCertificate>> IssueAsync(
        Guid participantId, Func<CancellationToken, Task<CertificateDecision>> decide, CancellationToken token)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            try
            {
                var decision = await decide(token);
                if (!decision.IsNew) return decision.Answer;
                var kept = await InsertAsync(decision.Answer.Value, token);
                await transaction.CommitAsync(token);
                return Result<ParticipationCertificate>.Success(kept);
            }
            catch (PostgresException failure) when (failure.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
            {
                logger.LogWarning(failure, "Certificate issuance conflict for participant {ParticipantId}, attempt {Attempt}",
                    participantId, attempt);
            }
        }

        return CertificateErrors.Busy;
    }

    public Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token) =>
        PendingCertificates.ListAsync(db, clock, limit, token);

    public async Task<KeptCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token)
    {
        var row = await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId)
            .SingleOrDefaultAsync(item => item.Id == certificateId, token);
        return row is null || row.ParticipantId != participantId && !await ReachesAsync(tenantId, row.ParticipantId, others, token)
            ? null
            : new KeptCertificate(CertificateSnapshots.Read(row.SnapshotJson), row.ArchiveKey);
    }

    public async Task<IReadOnlyDictionary<Guid, ParticipationCertificate>> OfAsync(
        Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken token)
    {
        var chosen = ids.ToArray();
        return (await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId).Where(row => chosen.Contains(row.Id))
                .Select(row => new { row.Id, row.SnapshotJson }).ToListAsync(token))
            .ToDictionary(row => row.Id, row => CertificateSnapshots.Read(row.SnapshotJson));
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
        var kept = await db.ParticipationCertificates.AsNoTracking().OfCompany(certificate.TenantId)
            .SingleAsync(item => item.ParticipantId == certificate.ParticipantId && item.SipatEventId == certificate.SipatEventId, token);
        return CertificateSnapshots.Read(kept.SnapshotJson);
    }
}
