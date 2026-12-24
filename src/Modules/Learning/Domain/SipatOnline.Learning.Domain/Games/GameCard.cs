using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>One card of the "Seguro ou arriscado?" game: a situation, whether it is safe, and why.</summary>
/// <param name="Number">Which card of the game it is (see <see cref="QuestionNumbers"/>); not written while it is in the place it was made in.</param>
public sealed record GameCard(string Text, bool Safe, string? Explanation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Number = null);
