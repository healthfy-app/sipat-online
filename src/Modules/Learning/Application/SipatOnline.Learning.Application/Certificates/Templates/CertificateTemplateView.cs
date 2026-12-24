namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>The company's template, if it has one, and the size that versions its certificate logo.</summary>
public sealed record CertificateTemplateView(StoredCertificateTemplate? Template, int? LogoSize);
