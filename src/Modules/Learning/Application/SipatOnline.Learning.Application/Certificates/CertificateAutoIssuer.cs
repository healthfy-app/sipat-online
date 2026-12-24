using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The certificate is issued as soon as the person concludes the training, not only when they open "Certificados": the
/// company finds in its list everyone who concluded. The date on it is the day they finished the last video.
/// </summary>
public sealed class CertificateAutoIssuer(ICertificateStore store, CertificateIssuing issuing, ICertificateArchiveLog log)
{
    /// <summary>How many it looks at in a round; the rest are issued in the next ones.</summary>
    public const int BatchSize = 200;

    /// <summary>How many certificates it issued.</summary>
    public async Task<int> IssuePendingAsync(CancellationToken token)
    {
        var issued = 0;
        foreach (var pending in await store.PendingAsync(BatchSize, token))
        {
            token.ThrowIfCancellationRequested();
            var request = new CertificateRequest(pending.TenantId, pending.ParticipantId, pending.SipatEventId, pending.CompletedAt);
            try
            {
                if ((await issuing.IssueAsync(request, token)).IsSuccess) issued++;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // what is kept of one person may not be readable: the list is of every company, oldest first, so they would
                // be at the head of it round after round, holding everyone else back
                log.NotIssued(pending.ParticipantId, exception);
            }
        }

        return issued;
    }
}
