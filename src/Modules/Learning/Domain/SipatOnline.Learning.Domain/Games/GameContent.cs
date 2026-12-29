namespace SipatOnline.Learning.Domain.Games;

public sealed record GameContent(
    string? ImageUrl,
    IReadOnlyList<string>? Items,
    IReadOnlyList<GamePair>? Pairs,
    IReadOnlyList<GameRisk>? Risks,
    int Columns = 2,
    IReadOnlyList<GameCard>? Cards = null,
    IReadOnlyList<GameGroup>? Groups = null);
