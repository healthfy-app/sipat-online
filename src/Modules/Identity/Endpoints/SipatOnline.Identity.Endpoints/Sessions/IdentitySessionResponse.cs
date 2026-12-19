using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Endpoints.Sessions;

/// <param name="Coordinates">The units they coordinate; none for who reaches the whole company, or nobody's.</param>
/// <param name="VideoStorageOrigin">Where the video files come from (see <see cref="IVideoStorageOrigin"/>); null when the API serves them.</param>
/// <param name="ClosedUntil">The company's last open day (yyyy-MM-dd), once it has passed; null while it is open.</param>
/// <param name="Roles">Read only by a tab left open on the version before the levels (1.16), which signs in with them; out in the next version.</param>
public sealed record IdentitySessionResponse(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    CompanyLevel Level,
    IReadOnlyList<CoordinatedUnit> Coordinates,
    SessionCan Can,
    string? VideoStorageOrigin = null,
    IReadOnlyList<string>? Roles = null,
    DateOnly? ClosedUntil = null)
{
    public static IdentitySessionResponse Of(IdentitySession session) => new(
        session.Id,
        session.LoginIdentifier,
        session.DisplayName,
        session.Reach.Level,
        session.Coordinates,
        SessionCan.Of(session.Reach, session.Learns, session.Resells),
        session.VideoStorageOrigin,
        session.Roles,
        session.ClosedUntil);
}
