using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>What the queue of the subtitles and the dubs reported, in the order it was said, and the causes of what went wrong.</summary>
internal sealed class FakeCaptionLog : ICaptionLog, IDubLog
{
    public List<string> Lines { get; } = [];

    public List<Exception> Causes { get; } = [];

    public void Captioned(Guid videoId, bool hasSpeech) => Lines.Add(hasSpeech ? "captioned" : "no speech");

    public void NotCaptioned(Guid videoId, Exception exception) => Fail("not captioned", exception);

    public void Translated(Guid videoId, string language) => Lines.Add($"translated {language}");

    public void NotTranslated(Guid videoId, string language, Exception exception) => Fail($"not translated {language}", exception);

    public void Held(DateTimeOffset resumeAt, bool daily) => Lines.Add("held");

    public void Dubbed(Guid videoId, string language, int characters) => Lines.Add($"dubbed {language}");

    public void NotDubbed(Guid videoId, string language, Exception exception) => Fail($"not dubbed {language}", exception);

    public void PeopleHeard(Guid videoId, int people) => Lines.Add($"{people} people heard");

    public void PeopleNotTold(Guid videoId, Exception exception) => Fail("people not told", exception);

    private void Fail(string line, Exception cause)
    {
        Lines.Add(line);
        Causes.Add(cause);
    }
}
