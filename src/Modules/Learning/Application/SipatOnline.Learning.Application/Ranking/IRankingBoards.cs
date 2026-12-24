using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who plays in a company, and what each one made.</summary>
public interface IRankingBoards
{
    /// <summary>
    /// Everyone, in order. Only the games marked as counting enter it, each with the person's best points. It may be a few
    /// seconds old: the whole company is added up at once, and everyone asks for it in the same week.
    /// </summary>
    Task<RankingBoard> GetAsync(Guid companyId, string period, CancellationToken cancellationToken);
}
