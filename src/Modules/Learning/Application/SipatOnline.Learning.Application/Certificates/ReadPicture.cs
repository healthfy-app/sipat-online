namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A picture read from what was sent; none when nothing new was sent for its place.</summary>
public sealed record ReadPicture(CertificateLogo? Picture);
