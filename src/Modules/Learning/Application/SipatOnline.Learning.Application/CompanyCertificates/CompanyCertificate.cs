namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>
/// A certificate beside its person in the overview, which already knows who each person is and where they work: a company of
/// thousands sends one short line per certificate.
/// </summary>
/// <param name="SipatEventId">The training it is for: the overview filters by it.</param>
public sealed record CompanyCertificate(
    Guid Id, Guid ParticipantId, Guid SipatEventId, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration);
