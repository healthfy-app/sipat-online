namespace SipatOnline.Identity.Application.Participants;

/// <summary>The unit asked for, or only who has none; neither, everyone within reach.</summary>
public sealed record ListParticipantProfilesQuery(Guid? UnitId, bool? Unplaced);
