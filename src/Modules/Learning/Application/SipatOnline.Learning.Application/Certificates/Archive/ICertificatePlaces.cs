using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>Where the PDF of each certificate of every company is.</summary>
public interface ICertificatePlaces
{
    /// <summary>The certificates with no PDF in the archive yet.</summary>
    Task<IReadOnlyList<CertificatePlace>> NotSavedAsync(CancellationToken token);

    /// <summary>A page of the ones already saved, always in the same order.</summary>
    Task<IReadOnlyList<CertificatePlace>> SavedAsync(int skip, int take, CancellationToken token);

    Task SetAsync(Guid certificateId, string archiveKey, CancellationToken token);
}
