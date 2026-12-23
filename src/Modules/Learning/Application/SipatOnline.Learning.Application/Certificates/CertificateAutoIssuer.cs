using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The certificate is issued as soon as the person concludes the training, not only when they open "Certificados": the
/// company finds in its list everyone who concluded. The date on it is the day they finished the last video.
/// </summary>
public sealed class CertificateAutoIssuer(ICertificateStore store, CertificateIssuing issuing)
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
            if ((await issuing.IssueAsync(request, token)).IsSuccess) issued++;
        }

        return issued;
    }
}
