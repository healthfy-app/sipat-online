namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>
/// One certificate of "Baixar todos": whose it is, of which training, the unit folder it goes in and where its PDF is saved
/// (null: not saved yet).
/// </summary>
public sealed record CertificateZipEntry(Guid Id, string DisplayName, string EventTitle, string? Unit, string? ArchiveKey);
