using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>Draws a certificate.</summary>
public interface ICertificatePdfRenderer
{
    byte[] Render(ParticipationCertificate certificate);
}
