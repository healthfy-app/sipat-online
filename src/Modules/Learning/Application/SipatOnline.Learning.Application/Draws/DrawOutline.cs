using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// A draw for the lists, without its whole urn: <see cref="PrizeDraw.Entries"/> holds only the entries of the people drawn
/// (their days, for the winners), and <see cref="UrnPeople"/> says how many were in the urn. Not for running or checking the draw.
/// </summary>
public sealed record DrawOutline(PrizeDraw Draw, int UrnPeople);
