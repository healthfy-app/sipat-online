namespace SipatOnline.Learning.Domain.Draws;

/// <summary>A day of a training as a draw set ahead sees it: its position (from 1), its name and its date, when it has one.</summary>
public sealed record DrawDay(Guid Id, int Number, string Title, DateOnly? Date)
{
    /// <summary>
    /// Whether a day of the training counts for a draw held on one of its days (both from 1): the days up to it do, and so
    /// does a day with no place in the training. Every day counts for a draw on no day.
    /// </summary>
    public static bool Counts(int? dayPosition, int? heldOn) => heldOn is null || dayPosition is null || dayPosition <= heldOn;
}
