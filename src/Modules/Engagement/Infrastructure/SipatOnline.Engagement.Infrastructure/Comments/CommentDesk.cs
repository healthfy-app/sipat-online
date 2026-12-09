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

/// <summary>The moderation's list: one page of it, and how many comments there are of each kind.</summary>
/// <param name="InPlan">The company's plan has the comments; without it the participants see none, and the operation still moderates what was written.</param>
public sealed record CommentDesk(bool Enabled, bool Operation, CommentCounts Counts, IReadOnlyList<CommentTraining> Trainings,
    IReadOnlyList<ModeratedComment> Items, bool More, bool InPlan);
