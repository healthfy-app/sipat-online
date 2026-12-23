using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>A video of the library with its Portuguese subtitles; <paramref name="Status"/> is null while it has none.</summary>
public sealed record LibraryCaptionRow(
    Guid VideoId, string Title, long DurationMilliseconds, string? Status, string? Error, int Attempts, DateTimeOffset? UpdatedAt);
