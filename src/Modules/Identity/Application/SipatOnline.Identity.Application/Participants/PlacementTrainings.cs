namespace SipatOnline.Identity.Application.Participants;

/// <summary>What a change of place did to the trainings: days given, untouched days taken back, and the trainings someone received.</summary>
public sealed record PlacementTrainings(int Added, int Removed, IReadOnlyList<string> ReceivedTrainings);
