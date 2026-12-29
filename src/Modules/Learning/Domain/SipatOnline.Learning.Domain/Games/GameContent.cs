using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Domain.Games;

/// <param name="Groups">Only in "Separa certo". The other games do not write it: another field in them would make every day already delivered look changed.</param>
public sealed record GameContent(
    string? ImageUrl,
    IReadOnlyList<string>? Items,
    IReadOnlyList<GamePair>? Pairs,
    IReadOnlyList<GameRisk>? Risks,
    int Columns = 2,
    IReadOnlyList<GameCard>? Cards = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<GameGroup>? Groups = null);
