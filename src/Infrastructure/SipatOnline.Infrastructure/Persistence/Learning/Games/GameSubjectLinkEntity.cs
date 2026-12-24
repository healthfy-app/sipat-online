namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

/// <summary>A game in an assunto, from the same list as the videos; a game can be in several.</summary>
public sealed class GameSubjectLinkEntity
{
    public Guid SubjectId { get; set; }

    public Guid ModuleId { get; set; }
}
