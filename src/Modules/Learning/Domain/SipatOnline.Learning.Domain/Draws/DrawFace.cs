namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Someone of the urn as the draw's show passes them by: their name, unit and picture (null: their initials).</summary>
public sealed record DrawFace(Guid PersonId, string Name, string? UnitName, string? Picture);
