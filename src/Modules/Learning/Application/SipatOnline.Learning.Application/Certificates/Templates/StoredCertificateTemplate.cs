using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>A company's certificate template: a row never changes, a change is a new one.</summary>
public sealed record StoredCertificateTemplate(Guid Id, CertificateTemplate Pictures);
