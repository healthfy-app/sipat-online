using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Infrastructure.Certificates;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// The certificate PDF carries the logo and the fonts and fits one portrait page with long names.
/// </summary>
public sealed class CertificatePdfTests : LearningEngagementScene
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CertificatePdf_EmbedsCompanyLogoAndFontsWithinOnePortraitPageForLongNames(bool demonstration)
    {
        var certificate = new ParticipationCertificate(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('W', 150), new string('M', 150), string.Join(" ", Enumerable.Repeat("Segurança e prevenção", 9)),
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1), 5055, DateTimeOffset.UtcNow, demonstration, "",
            new CertificateLogo(Logo, "image/png"));
        var bytes = new CertificatePdfRenderer().Render(certificate);
        using var stream = new MemoryStream(bytes);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Single(pdf.Pages);
        Assert.Equal(595, pdf.Pages[0].Width.Point);
        Assert.Equal(842, pdf.Pages[0].Height.Point);
        Assert.Contains(certificate.EventTitle, pdf.Info.Title);
        Assert.Contains(pdf.Internals.GetAllObjects().OfType<PdfDictionary>(), item => item.Elements.ContainsKey("/FontFile2"));
        Assert.Contains(pdf.Internals.GetAllObjects().OfType<PdfDictionary>(),
            item => item.Elements.GetName("/Subtype") == "/Image" && item.Elements.GetInteger("/Width") == 1);
    }
}
