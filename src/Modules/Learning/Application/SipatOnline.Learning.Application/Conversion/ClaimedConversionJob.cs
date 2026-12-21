namespace SipatOnline.Learning.Application.Conversion;

/// <summary>A job this instance has just claimed; <see cref="Attempts"/> already counts this run.</summary>
public sealed record ClaimedConversionJob(Guid JobId, Guid VideoId, int Attempts);
