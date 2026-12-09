using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A comment as the moderation sees it: who wrote it, where, and what was done or said about it.</summary>
/// <param name="Reports">What the open reports are about; never who reported.</param>
/// <param name="RemovedBy">Who of the moderation removed it; null when the author took it back.</param>
/// <param name="MayMute">Whoever reads may silence the author, and take their picture down.</param>
/// <param name="MayModerate">Whoever reads may take it down: what a coordinator's company said is there to be read.</param>
public sealed record ModeratedComment(long Id, Guid AuthorId, string Author, string? Picture, string? Unit, bool Mine, bool FromOperation,
    bool FromCompany, bool Muted, string Body, DateTimeOffset SentAt, string Video, string Training, bool Removed, string? RemovedBy,
    bool Hidden, bool Preserved, IReadOnlyList<string> Reports, CommentContext? Parent, IReadOnlyList<ModeratedComment> Replies, bool MayMute = false,
    bool MayModerate = false);
