namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>What someone asks. <paramref name="Page"/> is the address they were at; it is kept by its name.</summary>
public sealed record HelpAsk(string? Subject, string? Text, string? Page = null, string? Device = null, long? OriginId = null);
