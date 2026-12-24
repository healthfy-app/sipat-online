using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

public sealed record GameQuestionDto(string? Text, IReadOnlyList<string>? Options, int CorrectIndex)
{
    public static GameQuestionDto From(GameQuestion question) => new(question.Text, question.Options, question.CorrectIndex);

    internal GameQuestion ToQuestion() => new(Text ?? string.Empty, Options ?? [], CorrectIndex);
}
