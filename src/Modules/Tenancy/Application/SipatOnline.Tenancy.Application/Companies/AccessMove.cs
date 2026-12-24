namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Who moves a company's last open day, and where the change comes from.</summary>
/// <param name="Reason">What the operation typed for it, when it did.</param>
public sealed record AccessMove(string Actor, AccessOrigin Origin, string? Reason = null);
