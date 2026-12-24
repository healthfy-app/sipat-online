using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>Why a message was reported: what it is about (see <see cref="ReportCategory"/>) and, when they said it, the words of who reported.</summary>
public sealed record ChatComplaintGrounds(string Category, string? Reason);
