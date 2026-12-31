using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>Groups being chosen, not saved yet, to say who receives the training, or who is left out only for having no unit or no sector.</summary>
public sealed record AudiencePeopleQuery(IReadOnlyList<AudienceTarget>? Targets, bool LeftOut, ListAsked List);
