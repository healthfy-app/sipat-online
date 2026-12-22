namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>How one conversion run ended: converted with <see cref="Plan"/>, an error to record, or the lease lost.</summary>
public readonly record struct ConversionOutcome(string? Error, bool LeaseLost, RenditionPlan? Plan)
{
    public static ConversionOutcome Lost => new(null, LeaseLost: true, null);

    public static ConversionOutcome Converted(RenditionPlan plan) => new(null, LeaseLost: false, plan);

    public static ConversionOutcome Failure(string error) => new(error, LeaseLost: false, null);
}
