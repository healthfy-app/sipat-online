namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <param name="Data">The file sent; null when it is larger than a logo may be, so it was not read whole.</param>
public sealed record SetCertificateLogoCommand(Guid CompanyId, byte[]? Data, string? ContentType);
