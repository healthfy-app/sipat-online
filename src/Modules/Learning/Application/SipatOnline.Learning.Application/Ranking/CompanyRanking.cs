using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking for who administrates the company: its numbers, a page of its people, and its sectors and units.</summary>
/// <param name="Participants">How many people there are in what was asked, played or not.</param>
/// <param name="Players">How many of them made a point.</param>
/// <param name="Found">How many of these the search found: the page is out of them.</param>
public sealed record CompanyRanking(int Participants, int Players, int Games, int Stars, int Points, int Found,
    IReadOnlyList<PlacedPerson> People, IReadOnlyList<RankedGroup> Sectors, IReadOnlyList<RankedGroup> Units);
