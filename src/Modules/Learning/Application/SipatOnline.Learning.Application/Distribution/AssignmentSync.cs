namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What a change of place or of audience did: days given, days taken back, and the trainings someone received.</summary>
public sealed record AssignmentSync(int Added, int Removed, IReadOnlyList<string> ReceivedTrainings)
{
    public static AssignmentSync Nothing { get; } = new(0, 0, []);
}
