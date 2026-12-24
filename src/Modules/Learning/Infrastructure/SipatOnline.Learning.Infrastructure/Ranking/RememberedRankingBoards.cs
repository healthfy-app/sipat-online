using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>The boards, each kept for a few seconds.</summary>
public sealed class RememberedRankingBoards(EfRankingBoards boards, RankingMemory memory) : IRankingBoards
{
    public Task<RankingBoard> GetAsync(Guid companyId, string period, CancellationToken cancellationToken) =>
        memory.KeptAsync($"game-ranking:{companyId:N}:{period}", token => boards.GetAsync(companyId, period, token), cancellationToken);
}
