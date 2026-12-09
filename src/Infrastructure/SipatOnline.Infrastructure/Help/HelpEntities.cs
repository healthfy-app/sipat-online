using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Help;

/// <summary>Whose turn it is in a request.</summary>
public enum HelpStatus
{
    /// <summary>Of who answers.</summary>
    Waiting = 0,

    /// <summary>Of who asked.</summary>
    Answered = 1,

    Closed = 2
}

/// <summary>Which side of a request wrote a message.</summary>
public enum HelpSide
{
    Requester = 0,
    Company = 1,

    /// <summary>The operation (shown as "Equipe SIPAT Online", whoever of it wrote).</summary>
    Operation = 2
}

/// <summary>Who a frequent question is for.</summary>
public enum HelpAudience
{
    Everyone = 0,
    Participants = 1,
    Administration = 2
}

/// <summary>
/// Someone asked for help, and the conversation that came of it. There are two kinds, told apart by
/// <see cref="ToOperation"/>: a person asks the administration of their own company, and the administration asks the
/// operation for support. The second may be about one of the first (<see cref="OriginId"/>), and is another request.
/// </summary>
public sealed class HelpRequestEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid RequesterId { get; set; }

    /// <summary>The administration of the company asks the operation. It is the company's: anyone who administers it goes on with it.</summary>
    public bool ToOperation { get; set; }

    /// <summary>The person's request the administration asked for support about; null when it asked on its own.</summary>
    public long? OriginId { get; set; }

    /// <summary>What it is about (see <see cref="HelpSubjects"/>).</summary>
    public string Subject { get; set; } = HelpSubjects.Other;

    /// <summary>The beginning of what was asked, for the lists.</summary>
    public string Excerpt { get; set; } = string.Empty;

    public HelpStatus Status { get; set; }

    public DateTimeOffset OpenedAt { get; set; }

    public DateTimeOffset LastMessageAt { get; set; }

    /// <summary>Since when it waits for who answers; null while it does not.</summary>
    public DateTimeOffset? WaitingSince { get; set; }

    public DateTimeOffset? FirstAnsweredAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public Guid? ClosedBy { get; set; }

    /// <summary>The last answer. Past <see cref="RequesterReadId"/>, there is something new for who asked.</summary>
    public long LastAnswerId { get; set; }

    public long RequesterReadId { get; set; }

    /// <summary>Where the person was when they asked, by its name; null when it says nothing.</summary>
    public string? Page { get; set; }

    /// <summary>What they were using: browser, system, size of the screen, version.</summary>
    public string? Device { get; set; }

    /// <summary>The frequent question that came out of it.</summary>
    public Guid? ArticleId { get; set; }
}

public sealed class HelpMessageEntity
{
    public long Id { get; set; }

    public long RequestId { get; set; }

    public Guid TenantId { get; set; }

    public Guid AuthorId { get; set; }

    public HelpSide Side { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }
}

/// <summary>A frequent question, written by the operation for every company.</summary>
public sealed class HelpArticleEntity
{
    public Guid Id { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public string Subject { get; set; } = HelpSubjects.Other;

    public HelpAudience Audience { get; set; }

    public int Position { get; set; }

    /// <summary>Still being written, it shows only to the operation.</summary>
    public bool Published { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid UpdatedBy { get; set; }
}

/// <summary>What a request or a frequent question is about. Who asks picks one, each side from its own list.</summary>
public static class HelpSubjects
{
    public const string Other = "outro";

    private static readonly string[] OfPeople = ["video", "jogo", "treinamento", "certificado", "cadastro"];
    private static readonly string[] OfAdministration = ["pessoas", "conteudo", "jogo", "certificado", "relatorio", "aparencia", "plano"];

    /// <summary>The subject as it is kept: one nobody knows, or of the other side, is "another subject".</summary>
    public static string Of(string? value, bool toOperation) => Pick(value, toOperation ? OfAdministration : OfPeople);

    public static string OfAny(string? value) => Pick(value, [.. OfPeople, .. OfAdministration]);

    public static string NameOf(string subject) => subject switch
    {
        "video" => "Vídeo",
        "jogo" => "Jogos",
        "treinamento" => "Treinamento",
        "certificado" => "Certificado",
        "cadastro" => "Meu cadastro",
        "pessoas" => "Participantes e acessos",
        "conteudo" => "Conteúdos e vídeos",
        "relatorio" => "Acompanhamento e relatórios",
        "aparencia" => "Identidade visual",
        "plano" => "Plano e contrato",
        _ => "Outro assunto"
    };

    private static string Pick(string? value, string[] known) => value is not null && known.Contains(value) ? value : Other;
}

public sealed class HelpRequestEntityConfiguration : IEntityTypeConfiguration<HelpRequestEntity>
{
    public void Configure(EntityTypeBuilder<HelpRequestEntity> builder)
    {
        builder.ToTable("HelpRequests", "help");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).UseIdentityByDefaultColumn();
        builder.Property(request => request.Subject).HasMaxLength(30).IsRequired();
        builder.Property(request => request.Excerpt).HasMaxLength(HelpStorage.ExcerptLength).IsRequired();
        builder.Property(request => request.Page).HasMaxLength(HelpStorage.ContextLength);
        builder.Property(request => request.Device).HasMaxLength(HelpStorage.ContextLength);
        // what a person asked: read whenever they open the portal
        builder.HasIndex(request => new { request.RequesterId, request.ToOperation });
        // the queue of a company and the queue of the operation
        builder.HasIndex(request => new { request.TenantId, request.ToOperation, request.Status });
        builder.HasIndex(request => new { request.ToOperation, request.Status, request.WaitingSince });
        builder.HasIndex(request => request.LastMessageAt);
        builder.HasOne<HelpRequestEntity>().WithMany().HasForeignKey(request => request.OriginId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<HelpArticleEntity>().WithMany().HasForeignKey(request => request.ArticleId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class HelpMessageEntityConfiguration : IEntityTypeConfiguration<HelpMessageEntity>
{
    public void Configure(EntityTypeBuilder<HelpMessageEntity> builder)
    {
        builder.ToTable("HelpMessages", "help");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).UseIdentityByDefaultColumn();
        builder.Property(message => message.Body).HasMaxLength(HelpStorage.MaximumLength).IsRequired();
        builder.HasIndex(message => new { message.RequestId, message.Id });
        builder.HasIndex(message => message.AuthorId);
        builder.HasOne<HelpRequestEntity>().WithMany().HasForeignKey(message => message.RequestId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class HelpArticleEntityConfiguration : IEntityTypeConfiguration<HelpArticleEntity>
{
    public void Configure(EntityTypeBuilder<HelpArticleEntity> builder)
    {
        builder.ToTable("HelpArticles", "help");
        builder.HasKey(article => article.Id);
        builder.Property(article => article.Id).ValueGeneratedNever();
        builder.Property(article => article.Question).HasMaxLength(HelpStorage.QuestionLength).IsRequired();
        builder.Property(article => article.Answer).HasMaxLength(HelpStorage.AnswerLength).IsRequired();
        builder.Property(article => article.Subject).HasMaxLength(30).IsRequired();
    }
}
