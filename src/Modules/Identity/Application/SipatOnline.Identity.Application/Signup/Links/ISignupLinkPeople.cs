using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>The people behind the places a link has used.</summary>
public interface ISignupLinkPeople
{
    /// <summary>Who took the places of a link: in already or still waiting, and never who was refused, whose place went back.</summary>
    Task<Page<SignupLinkPerson>> OfLinkAsync(TenantId tenant, Guid linkId, ListAsked list, CancellationToken cancellationToken);
}
