using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Someone who took a place of a link: in already, or waiting to be let in.</summary>
/// <param name="PersonId">Their account; none while they wait.</param>
/// <param name="Person">Null when the account is gone; the place they took still counts.</param>
public sealed record SignupLinkPerson(Guid Id, Guid? PersonId, string? Person, string? Login, bool Waiting, DateTimeOffset SignedUpAt)
{
    public static ColumnOrder<SignupLinkPersonColumn> Latest { get; } = new(SignupLinkPersonColumn.SignedUpAt, true);
}
