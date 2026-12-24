namespace SipatOnline.Engagement.Application.Help;

/// <summary>Someone of a request, as the help shows them: the link to their picture, and the unit and the sector they work in, when they have them.</summary>
public sealed record HelpPerson(string Name, string? Picture, string? Unit, string? Sector);
