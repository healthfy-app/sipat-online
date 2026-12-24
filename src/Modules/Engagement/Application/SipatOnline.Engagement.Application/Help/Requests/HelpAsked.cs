namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>How many requests were opened about a subject, on one side.</summary>
public sealed record HelpAsked(string Subject, bool ToOperation, int Count);
