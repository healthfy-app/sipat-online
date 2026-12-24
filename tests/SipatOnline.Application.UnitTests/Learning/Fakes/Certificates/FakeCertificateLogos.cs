using SipatOnline.Learning.Application.Certificates.Pictures;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;

/// <summary>The logo of the one company of the test. Notes "logo" in the journal it shares with the transaction and the audit.</summary>
internal sealed class FakeCertificateLogos(List<string> journal, bool takesPictures = true) : ICertificateLogoStore, ICertificatePictures
{
    public byte[]? Logo { get; private set; }

    public Task<byte[]?> FindAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(Logo);

    public Task<int?> SizeAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(Logo?.Length);

    public Task SetAsync(Guid companyId, byte[] png, CancellationToken cancellationToken)
    {
        Logo = png;
        journal.Add("logo");
        return Task.CompletedTask;
    }

    public PictureCheck Check(byte[] data, int maximumBytes) => takesPictures ? new("image/png", null) : new(null, "não é uma imagem.");

    public bool TakesLogo(Guid companyId, byte[] data, string? contentType) => takesPictures;
}
