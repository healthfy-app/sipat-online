namespace SipatOnline.Learning.Application.Quality;

/// <summary>The PDF of a company's video quality and the name it is saved with.</summary>
public sealed record PlaybackQualitySummary(byte[] Pdf, string FileName);
