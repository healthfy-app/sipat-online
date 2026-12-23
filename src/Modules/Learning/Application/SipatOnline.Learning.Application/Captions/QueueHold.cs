using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The whole queue waits until <paramref name="ResumeAt"/>; <paramref name="Daily"/>: the free allocation of the day is used up.</summary>
public sealed record QueueHold(DateTimeOffset ResumeAt, bool Daily);
