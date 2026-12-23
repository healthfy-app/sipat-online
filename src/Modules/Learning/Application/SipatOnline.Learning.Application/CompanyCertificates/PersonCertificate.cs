namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>A certificate among the ones of its person.</summary>
public sealed record PersonCertificate(Guid Id, Guid SipatEventId, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration);
