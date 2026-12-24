namespace SipatOnline.Engagement.Domain.Help;

/// <summary>Who asks for help, and whom: a person the administration of their company, or the administration the operation.</summary>
public sealed record HelpRequester(Guid TenantId, Guid RequesterId, bool ToOperation);
