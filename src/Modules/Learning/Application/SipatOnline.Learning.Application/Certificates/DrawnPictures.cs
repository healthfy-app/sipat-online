using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The pictures a certificate is drawn with.</summary>
/// <param name="CompletedLater">Some of them came after it was issued: the PDF saved in the archive does not have them.</param>
public sealed record DrawnPictures(CertificateTemplate? Template, bool CompletedLater)
{
    public ParticipationCertificate On(ParticipationCertificate certificate) => certificate with { Template = Template };
}
