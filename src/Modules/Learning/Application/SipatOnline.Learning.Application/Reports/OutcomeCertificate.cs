namespace SipatOnline.Learning.Application.Reports;

/// <summary>A certificate as the panel of a person shows it.</summary>
public sealed record OutcomeCertificate(Guid Id, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration);
