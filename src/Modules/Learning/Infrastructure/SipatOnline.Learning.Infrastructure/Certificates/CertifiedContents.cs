namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>A training as its certificate tells it.</summary>
/// <param name="Total">Its contents (a day, a course).</param>
/// <param name="Completed">The ones the person concluded.</param>
/// <param name="Basis">The version of each content the certificate was given for.</param>
public sealed record CertifiedContents(int Total, int Completed, long DurationMilliseconds, bool IsDemonstration, string Basis,
    IReadOnlyList<string> Titles);
