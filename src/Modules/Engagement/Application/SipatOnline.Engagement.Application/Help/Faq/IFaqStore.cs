using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>The frequent questions, found and kept. Once a change of them is kept, the published ones are read again.</summary>
public interface IFaqStore
{
    /// <summary>The ones published, in their order. Everyone reads the same ones, so they may come from a moment ago.</summary>
    Task<IReadOnlyList<FaqEntry>> PublishedAsync(CancellationToken cancellationToken);

    /// <summary>All of them, in their order.</summary>
    Task<IReadOnlyList<FaqEntry>> AllAsync(CancellationToken cancellationToken);

    Task<FaqEntry?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>The place after the last one.</summary>
    Task<int> NextPositionAsync(CancellationToken cancellationToken);

    /// <summary>Keeps a new question, or one found as it is now.</summary>
    Task KeepAsync(FaqEntry entry, CancellationToken cancellationToken);

    /// <summary>False when there was none.</summary>
    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Puts them in this order, from the first on. False when they already were in it.</summary>
    Task<bool> OrderAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
}
