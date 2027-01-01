namespace SipatOnline.Engagement.Application.Help.Lists;

/// <param name="View">waiting, answered or closed, of what the companies asked; participants, of what their people asked them; or lately, of what either asked in the days the demand counts.</param>
/// <param name="Status">With participants: only the ones that are waiting, answered or closed.</param>
public sealed record OperationHelpQuery(string? View, string? Status, Guid? CompanyId, string? Subject, string? Search, int Offset);
