using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Mutes;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>What the moderation's desk shows of a comment to who reads it: whose name, who removed it, and what they may do.</summary>
public static class CommentDeskView
{
    private const string SomeoneOfTheModeration = "alguém da moderação";

    /// <summary>Who answered as the company, and is not of the units of who reads, is the company ("Administração").</summary>
    public static bool Veiled(CommentViewer viewer, bool fromCompany, Guid authorId, Guid? authorUnitId) =>
        fromCompany && authorId != viewer.User && !viewer.Reach.Covers(authorUnitId);

    /// <summary>
    /// Who removed a comment that was not the author's own removal: named to who reads the whole company or removed it
    /// themselves; to anyone else, someone of the moderation.
    /// </summary>
    public static string? RemovedBy(CommentViewer viewer, Guid authorId, Guid? removedBy, IReadOnlyDictionary<Guid, string> removers) =>
        removedBy is not { } by || by == authorId ? null
            : viewer.Reach.WholeCompany || by == viewer.User ? removers.GetValueOrDefault(by, SomeoneOfTheModeration) : SomeoneOfTheModeration;

    /// <summary>The training of a comment: its title, or, out of reach, deleted (to the whole company) or another one.</summary>
    public static string Training(CommentViewer viewer, IReadOnlyDictionary<Guid, string> titles, Guid trainingId) =>
        titles.GetValueOrDefault(trainingId, viewer.Reach.WholeCompany ? "Treinamento excluído" : "Outro treinamento");

    /// <summary>Who reads may silence the author: someone else, not of the operation, that they moderate.</summary>
    public static bool MayMute(CommentViewer viewer, Guid authorId, bool fromOperation, bool authorModerated) =>
        MuteRule.Allows(viewer.User, authorId, fromOperation, authorModerated);

    /// <summary>Who reads may moderate the comment: the whole company, their own, or of a person of their units.</summary>
    public static bool MayModerate(CommentViewer viewer, Guid authorId, bool fromOperation, Guid? authorUnitId) =>
        viewer.Reach.WholeCompany || authorId == viewer.User || (!fromOperation && viewer.Reach.Covers(authorUnitId));
}
