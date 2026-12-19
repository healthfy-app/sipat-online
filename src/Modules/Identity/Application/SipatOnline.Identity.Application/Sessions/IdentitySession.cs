using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>Whoever signed in, and how far they reach.</summary>
/// <param name="Coordinates">The units they coordinate; none for who reaches the whole company, or nobody's.</param>
/// <param name="Learns">Takes the trainings.</param>
/// <param name="Resells">Manages a partner: takes care of the partner's companies.</param>
/// <param name="VideoStorageOrigin">Where the video files come from; null when the API serves them.</param>
/// <param name="ClosedUntil">The company's last open day, once it has passed; null while the company is open.</param>
public sealed record IdentitySession(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    CompanyReach Reach,
    IReadOnlyList<CoordinatedUnit> Coordinates,
    bool Learns,
    string? VideoStorageOrigin,
    IReadOnlyList<string> Roles,
    bool Resells = false,
    DateOnly? ClosedUntil = null);
