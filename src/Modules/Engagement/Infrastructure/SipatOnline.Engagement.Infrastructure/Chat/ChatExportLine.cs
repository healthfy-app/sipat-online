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

public sealed record ChatExportLine(DateOnly From, DateOnly To, string RequestedBy, string Reason, int Messages, string Sha256, string ExportedBy, DateTimeOffset ExportedAt);
