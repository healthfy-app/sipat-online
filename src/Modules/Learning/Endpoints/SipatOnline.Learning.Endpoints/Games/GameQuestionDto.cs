using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

/// <param name="Number">Which question of the game it is: sent back as it came, its answers stay with it wherever it goes in the game.</param>
public sealed record GameQuestionDto(string? Text, IReadOnlyList<string>? Options, int CorrectIndex, int? Number = null)
{
    public static GameQuestionDto From(GameQuestion question) => new(question.Text, question.Options, question.CorrectIndex, question.Number);

    internal GameQuestion ToQuestion() => new(Text ?? string.Empty, Options ?? [], CorrectIndex, Number);
}
