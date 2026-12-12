using SipatOnline.Identity.Application.Accounts;

namespace SipatOnline.Identity.Application.Team;

/// <summary>How many got the units, and who was left out with the reason.</summary>
public sealed record Delegation(int Delegated, IReadOnlyList<KeptAccount> Kept);
