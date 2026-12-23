namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The certificate is issued as soon as the person concludes the training, not only when they open "Certificados": the
/// company finds in its list everyone who concluded. The date on it is the day they finished the last video.
/// </summary>
public sealed class CertificateAutoIssuer(ICertificateStore store)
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
            // the store fills the certificate from the training and checks again, inside its transaction, that the person
            // concluded it: only the id and the date are taken from here
            var request = new ParticipationCertificate(Guid.NewGuid(), pending.TenantId, pending.ParticipantId,
                pending.SipatEventId, string.Empty, string.Empty, string.Empty, default, default, 0, pending.CompletedAt,
                false, string.Empty);
            if ((await store.IssueAsync(request, token)).IsSuccess) issued++;
        }

        return issued;
    }
}
