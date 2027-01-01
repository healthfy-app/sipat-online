using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>What there is of a draw before it is made: who makes it, who of the training could go into its urn, and the days it can be put on, in order.</summary>
public sealed record UrnAhead(DrawManager Manager, IReadOnlyList<DrawCandidate> Candidates, IReadOnlyList<DrawDay> Days);
