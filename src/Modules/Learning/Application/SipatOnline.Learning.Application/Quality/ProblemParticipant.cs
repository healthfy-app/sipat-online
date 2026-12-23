namespace SipatOnline.Learning.Application.Quality;

public sealed record ProblemParticipant(
    Guid ParticipantId,
    string DisplayName,
    string LoginIdentifier,
    int Sessions,
    int NeverStarted,
    double StalledTimePercent);
