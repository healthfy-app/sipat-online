using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>One whole sentence of the speech, with the time it takes: what is translated and what is dubbed.</summary>
public sealed record CaptionSentence(double Start, double End, string Text);
