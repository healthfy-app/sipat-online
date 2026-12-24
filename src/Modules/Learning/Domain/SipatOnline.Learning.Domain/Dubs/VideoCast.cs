using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>
/// The people who speak in a video and the voice each one is dubbed in, no two of them the same. It is heard once and serves
/// every dub of the video; the operation corrects the voice of a person by hand.
/// </summary>
public sealed class VideoCast(Guid videoId, IEnumerable<CastMember> people, IReadOnlyList<SpeakingTurn> turns) : IDubCast
{
    /// <summary>Someone heard for less than this in the whole video, in seconds, is a slip of the listener, not one more person.</summary>
    private const double ShortestPart = 2.0;

    private readonly List<CastMember> people = [.. people];

    public Guid VideoId { get; } = videoId;

    /// <summary>In the order they come in.</summary>
    public IReadOnlyList<CastMember> People => people;

    /// <summary>When each of them speaks, in order.</summary>
    public IReadOnlyList<SpeakingTurn> Turns { get; } = turns;

    /// <summary>The cast of what was heard. Whoever speaks the most is always in it, and is the first to get a voice.</summary>
    public static VideoCast Of(Guid videoId, HeardPeople heard)
    {
        var parts = heard.Turns.GroupBy(turn => turn.Person).OrderByDescending(SecondsOf)
            .Where((part, place) => place == 0 || SecondsOf(part) >= ShortestPart).ToList();
        var numbers = parts.OrderBy(part => part.Min(turn => turn.Start))
            .Select((part, index) => (Heard: part.Key, Number: index + 1)).ToDictionary(person => person.Heard, person => person.Number);

        var people = new List<CastMember>(parts.Count);
        foreach (var part in parts)
            people.Add(new CastMember(numbers[part.Key], FreeRole(people, DubVoices.OfPitch(heard.PitchOf(part.Key)))));

        var turns = heard.Turns.Where(turn => numbers.ContainsKey(turn.Person)).OrderBy(turn => turn.Start)
            .Select(turn => turn with { Person = numbers[turn.Person] }).ToList();
        return new VideoCast(videoId, people.OrderBy(person => person.Number), turns);
    }

    /// <summary>
    /// Gives a person a voice of the other kind, one nobody has; everybody else keeps theirs. False when nobody has that number.
    /// </summary>
    public bool Recast(int person, string? voice)
    {
        var index = people.FindIndex(member => member.Number == person);
        if (index < 0) return false;

        var asked = DubVoices.OfPerson(voice);
        if (people[index].Role.Voice != asked) people[index] = people[index] with { Role = FreeRole(people, asked) };
        return true;
    }

    /// <summary>When a person is first heard, in seconds.</summary>
    public double FirstHeard(int person) => Turns.FirstOrDefault(turn => turn.Person == person)?.Start ?? 0;

    /// <summary>
    /// Each cue is of whoever speaks the most in it, and the sentences are put together inside what one person says: two people
    /// never end up in the same sentence.
    /// </summary>
    public IReadOnlyList<DubLine> LinesOf(IReadOnlyList<CaptionCue> cues)
    {
        var roles = people.ToDictionary(person => person.Number, person => person.Role);
        return Runs(cues)
            .SelectMany(run => CaptionSentences.Join(run.Cues).Select(sentence => new DubLine(sentence, roles[run.Person])))
            .ToList();
    }

    /// <summary>The cues that follow one another with the same person. One in which nobody was heard is of whoever spoke last.</summary>
    private List<(int Person, List<CaptionCue> Cues)> Runs(IReadOnlyList<CaptionCue> cues)
    {
        var runs = new List<(int Person, List<CaptionCue> Cues)>();
        foreach (var cue in cues)
        {
            var person = SpeakerOf(cue) ?? (runs.Count > 0 ? runs[^1].Person : people[0].Number);
            if (runs.Count == 0 || runs[^1].Person != person) runs.Add((person, []));
            runs[^1].Cues.Add(cue);
        }

        return runs;
    }

    private int? SpeakerOf(CaptionCue cue) => Turns
        .GroupBy(turn => turn.Person, turn => turn.Within(cue.Start, cue.End))
        .Where(part => part.Any(seconds => seconds > 0))
        .OrderByDescending(part => part.Sum())
        .Select(part => (int?)part.Key)
        .FirstOrDefault();

    /// <summary>The first voice of that kind nobody has.</summary>
    private static DubRole FreeRole(IReadOnlyList<CastMember> others, string voice)
    {
        var role = DubRole.First(voice);
        while (others.Any(member => member.Role == role)) role = role with { Place = role.Place + 1 };
        return role;
    }

    private static double SecondsOf(IEnumerable<SpeakingTurn> turns) => turns.Sum(turn => turn.Seconds);
}
