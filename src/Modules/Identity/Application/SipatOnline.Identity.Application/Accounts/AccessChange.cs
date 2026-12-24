using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>Whose access did change, and the units that were taken from them with it.</summary>
public sealed record AccessChange(IReadOnlyList<Guid> Changed, IReadOnlyCollection<CoordinationLink> Uncoordinated)
{
    /// <summary>Everyone already was as asked.</summary>
    public static AccessChange None { get; } = new([], []);
}
