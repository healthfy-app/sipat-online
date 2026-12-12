namespace SipatOnline.Identity.Application.Participants;

/// <summary>How many people moved, and what that did to their trainings: days given, untouched days taken back, trainings received.</summary>
public sealed record PlacementResult(
    int Changed,
    int Added,
    int Removed,
    IReadOnlyList<string> ReceivedTrainings,
    IReadOnlyList<MovedCoordinator>? Coordinators = null);
