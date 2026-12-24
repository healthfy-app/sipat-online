using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>One question of a game: how many answered it and how many got it right at the first try.</summary>
public sealed record QuestionMetric(int Index, string Text, int Answered, int Correct, IReadOnlyList<QuestionOptionMetric> Options)
{
    public static QuestionMetric Of(AskedQuestion question, IEnumerable<GivenAnswer> answers)
    {
        var given = answers.Where(answer => answer.Question == question.Number).ToArray();
        return new QuestionMetric(question.Place, question.Text, given.Sum(answer => answer.Times), given.Where(answer => answer.Correct).Sum(answer => answer.Times),
            [.. question.Options.Select((option, place) =>
                new QuestionOptionMetric(option, given.Where(answer => answer.Chosen == place).Sum(answer => answer.Times), place == question.CorrectIndex))]);
    }
}
