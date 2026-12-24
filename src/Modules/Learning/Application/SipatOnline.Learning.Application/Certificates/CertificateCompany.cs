using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The company as its certificates show it: its name and the logo the operation set.</summary>
public sealed record CertificateCompany(string Name, CertificateLogo? Logo);
