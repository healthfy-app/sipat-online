namespace SipatOnline.Identity.Application.Users;

public sealed record ParticipantPage(int Offset, int Limit, int TotalCount, IReadOnlyList<Participant> Items);
