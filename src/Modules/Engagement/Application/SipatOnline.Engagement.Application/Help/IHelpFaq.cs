using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The operation writing the frequent questions, with what people ask most.</summary>
public interface IHelpFaq
{
    Task<Result<HelpFaqDesk>> DeskAsync(CancellationToken token);

    Task<Result<HelpArticleRow>> SaveAsync(Guid? id, HelpArticleDraft draft, CancellationToken token);

    Task<Result<bool>> RemoveAsync(Guid id, CancellationToken token);

    Task<Result<bool>> OrderAsync(IReadOnlyList<Guid>? ids, CancellationToken token);
}
