namespace SipatOnline.Identity.Application.Team;

/// <summary>Someone in the company's administration, or who coordinates a unit of it. <c>PictureVersion</c>: null without a picture.</summary>
public sealed record TeamMember(Guid Id, string Name, string Login, bool IsActive, Guid? UnitId, string? UnitName, string? PictureVersion);
