namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>
/// Who was heard in a video: when each person speaks, with the numbers the listener gave them, and how high the voice of each
/// one is, in hertz (a person missing there could not be measured).
/// </summary>
public sealed record HeardPeople(IReadOnlyList<SpeakingTurn> Turns, IReadOnlyDictionary<int, double> Pitches)
{
    public double? PitchOf(int person) => Pitches.TryGetValue(person, out var pitch) ? pitch : null;
}
