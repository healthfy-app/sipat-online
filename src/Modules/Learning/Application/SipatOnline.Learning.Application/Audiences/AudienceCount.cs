namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// How many active participants an audience reaches, and how many it leaves out only because their registration has
/// no unit or no sector (people the administrator probably wants to place before publishing).
/// </summary>
public sealed record AudienceCount(int Receiving, int LeftOutUnplaced);
