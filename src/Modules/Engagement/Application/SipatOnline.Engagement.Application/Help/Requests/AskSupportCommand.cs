namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>The administration asks the operation, on its own or about what a person of the company asked (<see cref="HelpAsk.OriginId"/>).</summary>
public sealed record AskSupportCommand(HelpAsk Ask);
