using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The board of the one company there is, and each time it was asked for.</summary>
internal sealed class FakeRankingBoards(RankingBoard board) : IRankingBoards
{
    public List<(Guid Company, string Period)> Asked { get; } = [];

    public Task<RankingBoard> GetAsync(Guid companyId, string period, CancellationToken cancellationToken)
    {
        Asked.Add((companyId, period));
        return Task.FromResult(board);
    }
}
