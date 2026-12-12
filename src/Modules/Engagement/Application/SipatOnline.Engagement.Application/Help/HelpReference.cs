namespace SipatOnline.Engagement.Application.Help;

/// <summary>The other request one is tied to: the person's the support is about, or the support asked about the person's.</summary>
public sealed record HelpReference(long Id, string Requester, string Subject, string Excerpt, string Status);
