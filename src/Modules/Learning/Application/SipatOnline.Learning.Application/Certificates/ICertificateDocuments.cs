using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The PDFs of the certificates: the one saved in the archive, or drawn now when it is not saved yet.</summary>
public interface ICertificateDocuments
{
    Task<Stream> OpenAsync(ParticipationCertificate certificate, CancellationToken token);

    /// <summary>
    /// The PDFs of <paramref name="entries"/> in one .zip, a folder for each unit, ready to be read from the start. It is
    /// made on disk and leaves with the reader, so thousands of PDFs never sit in memory.
    /// </summary>
    Task<Stream> ZipAsync(Guid tenantId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token);
}
