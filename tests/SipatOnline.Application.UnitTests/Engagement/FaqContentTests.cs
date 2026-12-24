using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>What may be written as a frequent question.</summary>
public sealed class FaqContentTests
{
    [Fact]
    public void A_question_and_its_answer_say_something_and_fit()
    {
        Assert.Equal(HelpErrors.QuestionInvalid, Of(" ", "Assim.").Error);
        Assert.Equal(HelpErrors.QuestionInvalid, Of(Long(HelpLimits.QuestionLength + 1), "Assim.").Error);
        Assert.Equal(HelpErrors.AnswerInvalid, Of("Como entro?", " ").Error);
        Assert.Equal(HelpErrors.AnswerInvalid, Of("Como entro?", Long(HelpLimits.AnswerLength + 1)).Error);
        Assert.Equal(("Como entro?", "Assim."), (Of(" Como entro? ", " Assim. ").Value.Question, Of("Como entro?", "Assim.").Value.Answer));
    }

    // the same letter over and over is shortened before it is measured
    private static string Long(int length) => string.Concat(Enumerable.Repeat("ab", length))[..length];

    private static BuildingBlocks.Domain.Result<FaqContent> Of(string question, string answer) => FaqContent.Of(question, answer, null, null, published: true);
}
