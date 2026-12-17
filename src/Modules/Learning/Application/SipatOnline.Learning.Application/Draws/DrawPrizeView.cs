namespace SipatOnline.Learning.Application.Draws;

/// <summary>A prize as the screens show it: its place, its name when given, and the address of its photo when it has one.</summary>
public sealed record DrawPrizeView(int Prize, string? Name, string? Photo);
