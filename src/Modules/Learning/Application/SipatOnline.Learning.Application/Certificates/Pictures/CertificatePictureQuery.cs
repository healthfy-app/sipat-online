namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>A picture of one of the templates of the company of the request.</summary>
/// <param name="Slot">cover, emblem or footer.</param>
public sealed record CertificatePictureQuery(Guid TemplateId, string Slot);
