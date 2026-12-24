using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>The two ways into the company of <see cref="SignupWorld"/>: a link with a key, and its login page.</summary>
internal static class SignupWorldLinks
{
    public static SignupLinkRecord WithKey(TenantId tenant) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenant,
            Name = "Obra Norte",
            KeyHash = SignupKey.Hash(SignupKey.Normalize(SignupWorld.Key)!),
            ExpiresAt = SignupWorld.Now.AddDays(7),
            MaxPeople = 100,
            AskPlace = false,
            Registration = SignupField.Required
        };

    public static SignupLinkRecord AtLogin(TenantId tenant) =>
        new()
        {
            TenantId = tenant,
            Name = SignupDoor.Name,
            AtLogin = true,
            ExpiresAt = DateTimeOffset.MaxValue,
            MaxPeople = int.MaxValue,
            AskPlace = false,
            Registration = SignupField.Required,
            Picture = SignupField.Optional
        };
}
