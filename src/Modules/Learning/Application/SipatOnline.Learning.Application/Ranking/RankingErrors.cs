using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The refusals of the games ranking.</summary>
public static class RankingErrors
{
    /// <summary>The ranking is of the people of a company: outside one there is none to see.</summary>
    public static DomainError CompanyRequired { get; } =
        new("learning.ranking.company_required", "O ranking é das pessoas de uma empresa. Entre em uma para ver o dela.", ErrorKind.Forbidden);
}
