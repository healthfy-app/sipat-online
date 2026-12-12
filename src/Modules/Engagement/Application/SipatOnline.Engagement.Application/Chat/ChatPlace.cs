namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A group of the chat: the general one (no unit) or a unit's.</summary>
public sealed record ChatPlace(Guid? Unit)
{
    public Guid Key => Unit ?? Guid.Empty;
}
