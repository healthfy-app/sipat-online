using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <param name="Group">"todos", "geral" or a unit's id.</param>
public sealed record ChatExportRequest(DateOnly From, DateOnly To, string? Group, string? RequestedBy, string? Reason, bool Preserve);
