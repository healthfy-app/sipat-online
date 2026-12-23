namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningLessonEntity
{
    /// <summary>Nome da aula do curso a que este vídeo pertence (agrupa a lista do participante).</summary>
    public string? SectionTitle { get; set; }

    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid TrackId { get; set; }

    public Guid RevisionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string ProviderAssetReference { get; set; } = string.Empty;

    public long DurationMilliseconds { get; set; }

    public int Position { get; set; }

    /// <summary>Extra (YouTube ou Vimeo): aparece para o participante, mas nunca conta para progresso ou certificado.</summary>
    public bool IsBonus { get; set; }
}
