using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking of the units, or of the sectors.</summary>
/// <param name="Best">The points per person of the first one.</param>
/// <param name="Mine">The one who is looking is of.</param>
public sealed record GroupRanking(RankingHead Head, int Ranked, int Best, RankedGroup? Mine, IReadOnlyList<RankedGroup> Groups) : ParticipantRanking;
