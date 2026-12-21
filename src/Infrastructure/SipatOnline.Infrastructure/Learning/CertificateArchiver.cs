using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>Wakes the archive as soon as a certificate is issued, instead of at its next round.</summary>
public sealed class CertificateArchiveSignal
{
    private readonly SemaphoreSlim pending = new(0, 1);

    public void Notify()
    {
        try
        {
            pending.Release();
        }
        catch (SemaphoreFullException)
        {
            // already signalled; one round takes every certificate issued before it
        }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        pending.WaitAsync(timeout, cancellationToken);
}

/// <summary>
/// Keeps the archive in step with the certificates: it saves the PDF of each certificate not saved yet (the new ones, and
/// those issued before the archive existed) and moves to its new place the PDF of someone whose company, unit, sector or
/// name changed. Each certificate is drawn once, with the template it was issued with; afterwards it is only moved.
/// </summary>
public sealed class CertificateArchiver(
    PlatformDbContext db,
    ILearningEngagementStore store,
    ICertificatePdfRenderer renderer,
    ICertificateArchive archive,
    ILogger<CertificateArchiver> logger)
{
    /// <summary>How many certificates of the full check are read at a time.</summary>
    private const int SweepPage = 500;

    /// <summary>
    /// How many PDFs it saved or moved. Each round saves the certificates not saved yet (a partial index keeps the search
    /// to them); <paramref name="everyCertificate"/> also checks, a page at a time, the place of every certificate saved
    /// before, for the people whose company, unit, sector or name changed.
    /// </summary>
    public async Task<int> ArchiveAsync(bool everyCertificate, CancellationToken token)
    {
        if (!archive.IsAvailable) return 0;
        var done = await ArchiveAsync(await Places(db.ParticipationCertificates.AsNoTracking()
            .Where(certificate => certificate.ArchiveKey == null)).ToListAsync(token), token);
        if (!everyCertificate) return done;
        for (var skip = 0; ; skip += SweepPage)
        {
            var page = await Places(db.ParticipationCertificates.AsNoTracking().Where(certificate => certificate.ArchiveKey != null)
                .OrderBy(certificate => certificate.Id).Skip(skip).Take(SweepPage)).ToListAsync(token);
            done += await ArchiveAsync(page, token);
            if (page.Count < SweepPage) return done;
        }
    }

    /// <summary>Only small columns: the place each certificate should be in is worked out here and compared.</summary>
    private IQueryable<Place> Places(IQueryable<ParticipationCertificateEntity> certificates) =>
        from certificate in certificates
        join user in db.Users.AsNoTracking() on certificate.ParticipantId equals user.Id
        join company in db.Tenants.AsNoTracking() on certificate.TenantId equals company.Id
        join unit in db.CompanyUnits.AsNoTracking() on user.UnitId equals (Guid?)unit.Id into units
        from unit in units.DefaultIfEmpty()
        join sector in db.CompanySectors.AsNoTracking() on user.SectorId equals (Guid?)sector.Id into sectors
        from sector in sectors.DefaultIfEmpty()
        select new Place
        {
            Id = certificate.Id,
            TenantId = certificate.TenantId,
            ArchiveKey = certificate.ArchiveKey,
            IssuedAt = certificate.IssuedAt,
            EventTitle = certificate.EventTitle,
            CompanyKey = company.Key,
            DisplayName = user.DisplayName,
            EmployeeIdentifier = user.EmployeeIdentifier,
            UnitName = unit == null ? null : unit.Name,
            SectorName = sector == null ? null : sector.Name
        };

    private async Task<int> ArchiveAsync(IReadOnlyList<Place> certificates, CancellationToken token)
    {
        var done = 0;
        foreach (var item in certificates)
        {
            var key = CertificateArchivePath.For(item.CompanyKey, item.UnitName, item.SectorName, item.DisplayName,
                item.EmployeeIdentifier, item.IssuedAt, item.EventTitle, item.Id);
            if (item.ArchiveKey == key) continue;
            try
            {
                // moved when it was saved before; drawn again only if nothing is at the old place
                if (item.ArchiveKey is null || !await archive.MoveAsync(item.ArchiveKey, key, token))
                {
                    var certificate = await store.FindCertificateAsync(item.TenantId, Guid.Empty, item.Id, PeopleScope.Everyone, token);
                    if (certificate is null) continue;
                    await archive.SaveAsync(key, renderer.Render(certificate), token);
                }

                await db.ParticipationCertificates.Where(row => row.Id == item.Id)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.ArchiveKey, key), token);
                done++;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // one certificate that fails does not hold the others back; it is tried again at the next round
                logger.LogError(exception, "The certificate {CertificateId} could not be saved in the archive", item.Id);
            }
        }

        return done;
    }

    /// <summary>The PDF of a certificate: the one saved in the archive, or drawn now when it is not saved yet.</summary>
    public async Task<Stream> OpenAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        var key = archive.IsAvailable && !certificate.PicturesCompleted
            ? await db.ParticipationCertificates.AsNoTracking().Where(row => row.Id == certificate.Id).Select(row => row.ArchiveKey).SingleOrDefaultAsync(token)
            : null;
        return await OpenAsync(certificate, key, token);
    }

    /// <summary>
    /// "Baixar todos": the PDFs of <paramref name="entries"/> in a .zip written to <paramref name="target"/>, one folder per
    /// unit. The certificates are read a batch at a time (one query per batch, not one per certificate) and the pictures
    /// of each template once.
    /// </summary>
    public async Task WriteZipAsync(Stream target, Guid tenantId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token)
    {
        using var zip = new System.IO.Compression.ZipArchive(target, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var templates = new Dictionary<Guid, (CertificateTemplate? Issued, CertificateTemplate? Completed)>();
        foreach (var batch in entries.Chunk(ZipBatch))
        {
            var ids = batch.Select(entry => entry.Id).ToArray();
            var snapshots = await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId).Where(row => ids.Contains(row.Id))
                .Select(row => new { row.Id, row.SnapshotJson }).ToDictionaryAsync(row => row.Id, row => row.SnapshotJson, token);
            foreach (var entry in batch)
            {
                if (!snapshots.TryGetValue(entry.Id, out var json)) continue;
                var certificate = EfLearningEngagementStore.Deserialize(json);
                var templateKey = certificate.TemplateId ?? Guid.Empty;
                if (!templates.TryGetValue(templateKey, out var template))
                {
                    var issued = await CertificateTemplates.FindAsync(db, tenantId, certificate.TemplateId, token);
                    templates[templateKey] = template = (issued, await CertificateTemplates.CompleteAsync(db, tenantId, issued, token));
                }

                certificate = certificate with { Template = template.Completed, PicturesCompleted = template.Completed != template.Issued };
                var name = $"{ZipName(entry.Unit ?? "Sem unidade")}/{ZipName($"{entry.DisplayName} - {entry.EventTitle}")}";
                var entryName = used.Add(name) ? $"{name}.pdf" : $"{name} - {entry.Id.ToString("N")[..8]}.pdf";
                await using var document = await OpenAsync(certificate, entry.ArchiveKey, token);
                await using var output = zip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Fastest).Open();
                await document.CopyToAsync(output, token);
            }
        }
    }

    /// <summary>How many certificates of the .zip are read from the database at a time.</summary>
    private const int ZipBatch = 100;

    private static string ZipName(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(text.Select(character => invalid.Contains(character) || character is '/' or '\\' or ':' ? '-' : character).ToArray()).Trim();
        return clean.Length > 120 ? clean[..120].Trim() : clean;
    }

    /// <summary>The PDF of a certificate whose place in the archive (<paramref name="key"/>) was already read.</summary>
    private async Task<Stream> OpenAsync(ParticipationCertificate certificate, string? key, CancellationToken token)
    {
        // one that got pictures after it was issued is drawn with them; the PDF kept in the archive stays as it was issued
        if (archive.IsAvailable && !certificate.PicturesCompleted)
        {
            try
            {
                if (key is not null && await archive.OpenReadAsync(key, token) is { } saved) return saved;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // the archive out of reach must not keep the person from their certificate
                logger.LogWarning(exception, "The certificate {CertificateId} could not be read from the archive", certificate.Id);
            }
        }

        return new MemoryStream(renderer.Render(certificate), writable: false);
    }

    private sealed class Place
    {
        public Guid Id { get; init; }
        public Guid TenantId { get; init; }
        public string? ArchiveKey { get; init; }
        public DateTimeOffset IssuedAt { get; init; }
        public string EventTitle { get; init; } = string.Empty;
        public string CompanyKey { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string EmployeeIdentifier { get; init; } = string.Empty;
        public string? UnitName { get; init; }
        public string? SectorName { get; init; }
    }
}

/// <summary>
/// The certificates of this instance: a round at start, one every few minutes and one as soon as a certificate is issued.
/// Each round issues the certificates of whoever concluded a training, then saves and moves the PDFs. Two instances doing
/// the same round issue each certificate once (the database keeps one per person and training) and save the same PDF at the same key.
/// </summary>
public sealed class CertificateArchiveWorker(
    IServiceScopeFactory scopes,
    CertificateArchiveSignal signal,
    ICertificateArchive archive,
    ILogger<CertificateArchiveWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        // the full check of every certificate's place runs at start and then once in a while; in between, only the new ones
        long? lastFullSweep = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                // first the certificates of whoever concluded since the last round, so they go to the archive in this one
                var issued = await scope.ServiceProvider.GetRequiredService<CertificateAutoIssuer>().IssuePendingAsync(stoppingToken);
                if (issued > 0) logger.LogInformation("{Count} certificates issued to people who concluded their training", issued);
                if (archive.IsAvailable)
                {
                    var everyCertificate = lastFullSweep is not { } last ||
                        Stopwatch.GetElapsedTime(last) >= CertificateArchiveOptions.FullSweep;
                    var count = await scope.ServiceProvider.GetRequiredService<CertificateArchiver>().ArchiveAsync(everyCertificate, stoppingToken);
                    if (everyCertificate) lastFullSweep = Stopwatch.GetTimestamp();
                    if (count > 0) logger.LogInformation("{Count} certificates saved or moved in the archive", count);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // usually the database is out of reach, or not migrated yet while the API starts: tried again later
                logger.LogWarning(exception, "The certificate archive could not read the certificates");
            }

            try
            {
                // a pause first, so a busy day of issued certificates does not run the rounds back to back; a signal
                // given during it is kept and starts the next round right after
                await Task.Delay(CertificateArchiveOptions.Pause, stoppingToken);
                await signal.WaitAsync(CertificateArchiveOptions.Interval - CertificateArchiveOptions.Pause, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }
}
