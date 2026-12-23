using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>PDFs of nothing, and what was asked to go in the .zip.</summary>
internal sealed class FakeCertificateDocuments : ICertificateDocuments
{
    public IReadOnlyList<CertificateZipEntry>? Zipped { get; private set; }

    public Task<Stream> OpenAsync(ParticipationCertificate certificate, CancellationToken token) => Task.FromResult(Stream.Null);

    public Task<Stream> ZipAsync(Guid tenantId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token)
    {
        Zipped = entries;
        return Task.FromResult(Stream.Null);
    }
}
