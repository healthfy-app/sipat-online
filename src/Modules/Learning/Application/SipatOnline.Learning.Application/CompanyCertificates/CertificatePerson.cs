namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>One line of the page: the person, how many certificates they have and the latest.</summary>
public sealed record CertificatePerson(Guid ParticipantId, string ParticipantName, string Login, string? RegistrationNumber, bool IsActive,
    string? UnitName, string? SectorName, int Count, PersonCertificate Latest);
