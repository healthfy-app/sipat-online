using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>
/// What was heard in a video: the pieces its sound was cut into, in order, each <paramref name="PieceSeconds"/> long.
/// The times of each piece start again from zero.
/// </summary>
public sealed record HeardSpeech(IReadOnlyList<IReadOnlyList<SpeechSegment>> Pieces, double PieceSeconds);
