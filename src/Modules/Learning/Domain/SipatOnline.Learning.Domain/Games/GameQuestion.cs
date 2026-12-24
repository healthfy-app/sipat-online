using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>A question of a quiz or of a scenario, its alternatives and which one is right.</summary>
/// <param name="Number">Which question of the game it is (see <see cref="QuestionNumbers"/>); not written while it is in the place it was made in.</param>
public sealed record GameQuestion(string Text, IReadOnlyList<string> Options, int CorrectIndex,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Number = null);
