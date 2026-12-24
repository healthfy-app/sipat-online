namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>
/// How much a subject is asked about, and how many questions there are published about it: the ones asked a lot and
/// without any are the ones to write.
/// </summary>
public sealed record HelpDemand(string Subject, int Requests, int FromPeople, int FromCompanies, int Articles);
