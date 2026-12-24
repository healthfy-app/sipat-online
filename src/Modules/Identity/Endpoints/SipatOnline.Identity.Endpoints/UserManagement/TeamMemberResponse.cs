using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Contracts;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>Someone of the team, with the address of their picture; null without one.</summary>
public sealed record TeamMemberResponse(Guid Id, string Name, string Login, bool IsActive, Guid? UnitId, string? UnitName, string? Picture)
{
    public static TeamMemberResponse Of(TeamMember member) => new(member.Id, member.Name, member.Login, member.IsActive, member.UnitId,
        member.UnitName, ProfilePictureAddress.Of(member.Id, member.PictureVersion));
}
