using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>How one conversion run ended: converted with <see cref="Plan"/>, an error to record, or the job taken over by another worker.</summary>
public sealed record ConversionOutcome(string? Error, bool TakenOver, RenditionPlan? Plan)
{
    public static ConversionOutcome Lost { get; } = new(null, TakenOver: true, null);

    public static ConversionOutcome Converted(RenditionPlan plan) => new(null, TakenOver: false, plan);

    public static ConversionOutcome Failure(string error) => new(error, TakenOver: false, null);
}
