using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// The help as the chat shows it, with everything that is new, so the chat asks for nothing else. <paramref name="Asks"/>:
/// the person asks the administration of the company; <paramref name="Answers"/>: they answer people. The administration
/// answers everyone and asks the operation (<paramref name="Support"/>); a coordinator does both: answers the people of
/// their units and asks the administration.
/// </summary>
/// <param name="Waiting">The people who wait for who answers.</param>
/// <param name="Unread">The answers not read: to the person, or to the company's support.</param>
/// <param name="Open">What the person, or the company at the operation, asked and is not over.</param>
public sealed record ChatHelp(bool Asks, bool Answers, int Waiting, int Unread, int Open, bool Support = false);
