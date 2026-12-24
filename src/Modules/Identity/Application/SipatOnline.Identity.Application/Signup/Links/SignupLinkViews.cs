using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>A link, and the door of the login page, as the company sees them.</summary>
public sealed class SignupLinkViews(SignupLinkKeys keys, TimeProvider clock)
{
    public SignupLinkView Link(SignupLinkRecord link, int waiting) => new(link.Id, link.Name, keys.Shown(link),
        !link.IsOpen ? "closed" : link.ExpiresAt <= clock.GetUtcNow() ? "expired" : link.UsedCount >= link.MaxPeople ? "full" : "open",
        link.UnitId, link.SectorId, link.Gate == SignupGate.RosterOnly, link.MaxPeople, link.UsedCount, waiting, link.ExpiresAt, link.IsOpen,
        SignupFieldText.Of(link.Registration), SignupFieldText.Of(link.Email), SignupFieldText.Of(link.Phone), SignupFieldText.Of(link.Picture), link.CreatedAt,
        link.Misses, SignupGuard.IsGuarded(link.Misses, link.MaxPeople), link.Instant, link.Gate == SignupGate.Direct);

    public static SignupDoorView Door(SignupLinkRecord door, int waiting, int? maxPeople) => new(door.Id == Guid.Empty ? null : door.Id,
        door.IsOpen, door.Gate == SignupGate.RosterOnly, door.AskPlace, SignupFieldText.Of(door.Registration), SignupFieldText.Of(door.Email),
        SignupFieldText.Of(door.Phone), SignupFieldText.Of(door.Picture), waiting, door.UsedCount, waiting >= SignupDoor.WaitingLimit(maxPeople),
        door.Gate == SignupGate.Direct);
}
