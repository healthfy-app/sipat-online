using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The frequent questions, found and kept. What is found is changed and handed back with <see cref="Put"/>, then saved.</summary>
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

    /// <summary>A new question, or what changed in one found, for the next save.</summary>
    void Put(FaqEntry entry);

    void Remove(FaqEntry entry);

    /// <summary>Saves everything pending, and the published ones are read again.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
