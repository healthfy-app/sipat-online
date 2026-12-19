namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The operation's answer to a partner that asked on the site: approved, or not.</summary>
public sealed record DecidePartnerApplicationCommand(Guid PartnerId, bool Approve);
