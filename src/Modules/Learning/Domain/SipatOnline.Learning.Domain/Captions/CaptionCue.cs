using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>What the player shows at once: a few words, from one second of the video to another.</summary>
public sealed record CaptionCue(double Start, double End, string Text);
