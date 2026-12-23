namespace SipatOnline.Learning.Application.Certificates;

/// <summary>How this installation issues certificates.</summary>
/// <param name="IsDemonstration">It is one to try the product on: every certificate says it is a demonstration.</param>
public sealed record CertificateSettings(bool IsDemonstration);
