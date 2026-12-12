namespace SipatOnline.Identity.Application.Team;

/// <summary><c>Own</c>: each one coordinates the unit they are of; otherwise everyone coordinates these.</summary>
public sealed record DelegationRequest(IReadOnlyList<Guid>? UserIds, IReadOnlyList<Guid>? UnitIds, bool Own = false);
