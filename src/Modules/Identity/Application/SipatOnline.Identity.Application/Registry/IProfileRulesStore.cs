namespace SipatOnline.Identity.Application.Registry;

/// <summary>The profile fields a company once marked as required. A change is saved with <see cref="IRegistryStore.SaveAsync"/>.</summary>
public interface IProfileRulesStore
{
    /// <summary>The fields, for the next save; false when nothing changed.</summary>
    Task<bool> PutAsync(Guid tenant, ProfileRules rules, CancellationToken cancellationToken);
}
