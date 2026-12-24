using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>What is read to show a request: what was said, the people of it, the requests it is tied to, and the name of its company.</summary>
public sealed record HelpThreadRows(IReadOnlyList<HelpEntry> Said, IReadOnlyDictionary<Guid, HelpPerson> People, HelpReference? Origin, HelpReference? Support, string? Company);
