using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>A 720p just made: its size, how long it plays, and the picture its card shows (null when there is none to take).</summary>
public sealed record MadeVideo(long SizeBytes, long? DurationMilliseconds, byte[]? Picture);
