namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>
/// What a query of the participants' side leaves out: when <see cref="Applies"/>, the trainings that ended at or before
/// <see cref="Now"/>. Decided by <see cref="TrainingWindow.FreezeAsync"/>; the query only filters.
/// </summary>
/// <param name="Applies">The company has a term and whoever asks is not the operation.</param>
/// <param name="Now">The moment of the request.</param>
public sealed record TrainingFreeze(bool Applies, DateTimeOffset Now)
{
    /// <summary>Nothing is frozen: the query is the one of a company with no term.</summary>
    public static TrainingFreeze None { get; } = new(false, default);
}
