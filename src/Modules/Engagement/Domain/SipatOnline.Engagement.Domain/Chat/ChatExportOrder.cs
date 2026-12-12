using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>Who of the company asked the operation for the export, and why: both are written in the file and kept.</summary>
public sealed record ChatExportOrder(string RequestedBy, string Reason)
{
    public static Result<ChatExportOrder> Of(string? requestedBy, string? reason)
    {
        var who = requestedBy?.Trim() ?? string.Empty;
        var why = reason?.Trim() ?? string.Empty;
        if (who.Length is < ChatLimits.RequesterMinimum or > ChatLimits.RequesterMaximum) return Result<ChatExportOrder>.Failure(ChatErrors.Requester);
        if (why.Length is < ChatLimits.ExportReasonMinimum or > ChatLimits.ExportReasonMaximum) return Result<ChatExportOrder>.Failure(ChatErrors.ExportReason);
        return Result<ChatExportOrder>.Success(new ChatExportOrder(who, why));
    }

    /// <summary>The reason as the preserved messages keep it.</summary>
    public string PreservedReason => Reason.Length > ChatLimits.PreservedReasonLength ? Reason[..ChatLimits.PreservedReasonLength] : Reason;
}
