namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// How many partner applications the whole site takes in a stretch of time. Each one opens an address and an account and
/// writes to the operation: the per-address limit of the route does not stop many addresses at once from taking hundreds of
/// keys and filling the operation's mailbox.
/// </summary>
public interface IPartnerApplicationCeiling
{
    /// <summary>Takes one out of the stretch; false when the site has none left.</summary>
    bool TryTake();
}
