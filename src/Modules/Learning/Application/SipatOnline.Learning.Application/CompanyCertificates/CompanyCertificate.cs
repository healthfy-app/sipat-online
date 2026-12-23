namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>
/// One line of the company's certificates, with where its person is now; <paramref name="SipatEventId"/>: the training it is
/// for (the overview filters by it); <paramref name="Saved"/>: its PDF is already in the archive.
/// </summary>
public sealed record CompanyCertificate(Guid Id, Guid ParticipantId, string ParticipantName, string Login,
    string? RegistrationNumber, bool IsActive, Guid? UnitId, string? UnitName, Guid? SectorId, string? SectorName,
    Guid SipatEventId, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration, bool Saved);
