namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking of the people: the first ones and, further down, who is looking with their two neighbours.</summary>
/// <param name="Ranked">How many made a point.</param>
/// <param name="Participants">How many they are, played or not.</param>
/// <param name="Me">The card of who is looking; none for who does not play in the company.</param>
public sealed record PeopleRanking(RankingHead Head, int Ranked, int Participants, RankingCard? Me, IReadOnlyList<ShownPlayer> People) : ParticipantRanking;
