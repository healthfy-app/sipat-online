namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The PDF of a certificate, open to be handed over.</summary>
public sealed record CertificatePdf(Guid CertificateId, Stream Document)
{
    public string FileName => $"certificado-sipat-{CertificateId:N}.pdf";
}
