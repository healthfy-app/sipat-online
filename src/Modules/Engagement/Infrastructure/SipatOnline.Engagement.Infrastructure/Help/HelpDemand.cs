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

/// <summary>
/// How much a subject is asked about, and how many questions there are published about it: the ones asked a lot and
/// without any are the ones to write.
/// </summary>
public sealed record HelpDemand(string Subject, int Requests, int FromPeople, int FromCompanies, int Articles);
