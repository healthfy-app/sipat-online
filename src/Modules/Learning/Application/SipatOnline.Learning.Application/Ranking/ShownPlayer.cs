namespace SipatOnline.Learning.Application.Ranking;

/// <summary>A person of the list as who is looking sees them.</summary>
/// <param name="Avatar">Their character, on the podium only.</param>
public sealed record ShownPlayer(int Position, string Name, string? Unit, string? Sector, int Points, int Stars, string? Picture, string? Avatar, bool IsMe);
