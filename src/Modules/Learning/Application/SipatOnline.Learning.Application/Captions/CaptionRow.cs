using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The subtitles of a video in one language as they are kept, without the file itself.</summary>
public sealed record CaptionRow(
    string Language, string Status, bool HasVtt, string? Error, DateTimeOffset UpdatedAt, bool Revised, string? Engine);
