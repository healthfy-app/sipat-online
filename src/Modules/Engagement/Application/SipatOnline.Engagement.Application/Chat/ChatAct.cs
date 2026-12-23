namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What was done in the chat, as the history keeps it: who did it, and to what, by their numbers.</summary>
/// <param name="OnPerson">It was done to a person: the subject is their account.</param>
public sealed record ChatAct(DateTimeOffset At, string Action, string Actor, string Subject, bool OnPerson)
{
    /// <summary>The accounts it speaks of.</summary>
    public IEnumerable<Guid> People => new[] { Actor, OnPerson ? Subject : null }.Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty);
}
