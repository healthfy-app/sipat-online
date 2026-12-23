using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Reports;

public sealed record LearningParticipantReport(
    Guid ParticipantId,
    string LoginIdentifier,
    string DisplayName,
    IReadOnlyList<LearningExperience> Tracks);
