namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A picture drawn on a certificate.</summary>
public sealed record CertificateLogo(byte[] Data, string ContentType);
