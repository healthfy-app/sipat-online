namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>
/// Which voice says a line: a woman's or a man's, and which one of them. The first of each kind is the voice every dub had
/// while there was only one, so a video with one person sounds as it always did.
/// </summary>
public sealed record DubRole(string Voice, int Place)
{
    public static DubRole First(string voice) => new(voice, 0);
}
