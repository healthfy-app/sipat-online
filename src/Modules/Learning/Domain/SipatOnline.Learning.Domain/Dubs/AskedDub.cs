namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>What a dub was asked in, one of <see cref="DubVoices"/>, and when: the request a try of the queue answers.</summary>
public sealed record AskedDub(string Voice, DateTimeOffset At);
