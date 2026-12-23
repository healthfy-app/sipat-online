using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>The participant the settings name. Whoever has the login must be able to play the part: active, and nobody's administrator.</summary>
public sealed class SampleParticipant(DevelopmentParticipants participants, UserManager<PlatformIdentityUser> users, SampleParticipantOptions options)
{
    public bool IsConfigured => options.IsComplete;

    public async Task<Guid> EnsureAsync(Guid companyId, CancellationToken token)
    {
        var login = LoginIdentifier.Create(options.LoginIdentifier);
        var name = DisplayName.Create(options.DisplayName);
        if (!login.IsSuccess || !name.IsSuccess)
            throw new InvalidOperationException("The development learning participant login or display name is invalid.");
        if (await participants.FindAsync(companyId, login.Value, token) is { } stored)
        {
            if (!stored.IsActive) throw new InvalidOperationException("The configured development learning participant is inactive.");
            if (await users.IsInRoleAsync(stored, PlatformRoles.ClientAdmin))
                throw new InvalidOperationException("The development learning participant must not share an administrator account.");
        }

        return await participants.EnsureAsync(companyId, login.Value, name.Value, options.Password!, token);
    }
}
