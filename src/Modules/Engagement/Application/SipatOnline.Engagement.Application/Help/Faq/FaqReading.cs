using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>The frequent questions as they show in the help, each to who it is for, before anything is asked again.</summary>
public sealed class FaqReading(IFaqStore store)
{
    public async Task<IReadOnlyList<HelpArticle>> ForAsync(HelpAudience audience, CancellationToken cancellationToken) =>
        (await store.PublishedAsync(cancellationToken)).Where(item => item.Audience == HelpAudience.Everyone || item.Audience == audience)
            .Select(item => new HelpArticle(item.Id, item.Question, item.Answer, item.Subject)).ToArray();

    /// <summary>A question as the operation's desk shows it.</summary>
    public static HelpArticleRow Row(FaqEntry entry) =>
        new(entry.Id, entry.Question, entry.Answer, entry.Subject, FaqEntry.NameOf(entry.Audience), entry.Published, entry.UpdatedAt);
}
