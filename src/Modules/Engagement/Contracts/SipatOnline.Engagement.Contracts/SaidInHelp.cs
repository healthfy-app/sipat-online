namespace SipatOnline.Engagement.Contracts;

/// <summary>A message of a request for help, by its subject as people read it: asking, or answering who asked.</summary>
public sealed record SaidInHelp(DateTimeOffset SentAt, string Subject, string Body);
