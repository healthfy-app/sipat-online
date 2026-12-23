namespace SipatOnline.Learning.Application.Certificates;

/// <param name="Slot">cover, emblem or footer.</param>
public sealed record CertificatePictureQuery(Guid CompanyId, Guid TemplateId, string Slot);
