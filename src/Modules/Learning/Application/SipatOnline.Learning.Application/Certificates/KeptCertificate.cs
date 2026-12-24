using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A certificate already issued.</summary>
/// <param name="ArchiveKey">Where its PDF is in the archive; null when it is not saved yet.</param>
public sealed record KeptCertificate(ParticipationCertificate Certificate, string? ArchiveKey);
