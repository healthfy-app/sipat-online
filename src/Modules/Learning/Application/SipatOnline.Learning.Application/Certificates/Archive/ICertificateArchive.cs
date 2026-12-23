using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>The place the PDFs of the certificates are kept: the R2 bucket, or a folder where there is no R2 (local).</summary>
public interface ICertificateArchive
{
    /// <summary>False where nothing can be kept (no R2 and no folder): the certificate is drawn again at each download.</summary>
    bool IsAvailable { get; }

    Task SaveAsync(string key, byte[] document, CancellationToken token);

    /// <summary>The saved PDF, or null when nothing is saved at that key.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken token);

    /// <summary>Moves a saved PDF to another key; false when nothing was saved at the old one.</summary>
    Task<bool> MoveAsync(string from, string to, CancellationToken token);
}
