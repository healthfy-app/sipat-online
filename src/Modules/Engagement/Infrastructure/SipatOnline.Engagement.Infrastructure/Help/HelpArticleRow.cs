using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>A frequent question, as the operation writes it. <paramref name="Audience"/>: everyone, participants or administration.</summary>
public sealed record HelpArticleRow(Guid Id, string Question, string Answer, string Subject, string Audience, bool Published, DateTimeOffset UpdatedAt);
