namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The demonstration company a partner opens for itself: its name and its address.</summary>
public sealed record OpenPartnerDemoCommand(string? Name, string? Key);
