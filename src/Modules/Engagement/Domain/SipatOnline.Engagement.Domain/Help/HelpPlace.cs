namespace SipatOnline.Engagement.Domain.Help;

/// <summary>
/// Where the person was when they asked, out of the address of the page. The address comes from the browser, so only the
/// ones of our own screens say something. A day of a training, or a training, is said by its name, which has to be looked
/// up: <see cref="Day"/> and <see cref="Training"/> carry what to look for; <see cref="Name"/> is already the name
/// (<see cref="HelpPlaceNames"/>). <see cref="Learning"/>: the training is in the participant's own page.
/// </summary>
public sealed record HelpPlace(string? Name, Guid? Day, Guid? Training, bool Learning = false)
{
    public static HelpPlace Nowhere { get; } = new(null, null, null);

    public static HelpPlace Of(string? address)
    {
        if (address is not { Length: > 0 and <= 300 } || address[0] != '/') return Nowhere;
        var parts = address.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is ["learning", "tracks", var track, ..] && Guid.TryParse(track, out var day)) return new HelpPlace(null, day, null);
        if (parts is ["admin", "treinamentos", var training, ..] && Guid.TryParse(training, out var id)) return new HelpPlace(null, null, id);
        // the address of a training may bring its name instead of its id: then it is only the page
        if (parts is ["learning", "treinamentos", var mine] && Guid.TryParse(mine, out var own)) return new HelpPlace(null, null, own, Learning: true);
        return new HelpPlace(HelpPlaceNames.Screen(parts), null, null);
    }
}
