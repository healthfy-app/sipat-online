using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What a frequent question says, who it is for, and whether they already see it.</summary>
public sealed record FaqContent(string Question, string Answer, string Subject, HelpAudience Audience, bool Published)
{
    /// <summary>What the operation wrote, cleaned, or why it is not a frequent question.</summary>
    public static Result<FaqContent> Of(string? question, string? answer, string? subject, string? audience, bool published)
    {
        var asked = HelpWords.Question(question);
        if (asked.Length is 0 or > HelpLimits.QuestionLength) return HelpErrors.QuestionInvalid;
        var answered = TextGuard.Clean(answer);
        if (answered.Length is 0 or > HelpLimits.AnswerLength) return HelpErrors.AnswerInvalid;
        return Result<FaqContent>.Success(new FaqContent(asked, answered, HelpSubjects.OfAny(subject), FaqEntry.AudienceOf(audience), published));
    }
}
