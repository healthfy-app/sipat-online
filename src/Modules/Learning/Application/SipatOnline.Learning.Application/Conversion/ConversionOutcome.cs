using SipatOnline.Learning.Domain.Conversion;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>How one conversion run ended: converted with <see cref="Plan"/>, an error to record, or the job taken over by another worker.</summary>
public sealed record ConversionOutcome(ConversionError? Error, bool TakenOver, RenditionPlan? Plan)
{
    public static ConversionOutcome Lost { get; } = new(null, TakenOver: true, null);

    public static ConversionOutcome Converted(RenditionPlan plan) => new(null, TakenOver: false, plan);

    public static ConversionOutcome Failure(ConversionError error) => new(error, TakenOver: false, null);
}
