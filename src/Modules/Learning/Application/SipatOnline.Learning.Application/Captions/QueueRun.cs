using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the queue is making right now: of which video, since when, and what: a language of the subtitles, or <see cref="QueuedWork.Dubbing"/>.</summary>
public sealed record QueueRun(Guid VideoId, DateTimeOffset StartedAt, string Doing);
