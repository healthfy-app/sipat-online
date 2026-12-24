using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Profile;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>Turns who signed up into a participant of the company. Never anything but a participant, whatever was sent.</summary>
public sealed class SignupAccounts(PlatformDbContext db, UserManager<PlatformIdentityUser> users)
{
    public Task<Guid> ParticipantRoleAsync(CancellationToken token) =>
        db.Roles.AsNoTracking().Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant()).Select(role => role.Id).SingleAsync(token);

    /// <summary>Adds the account to what will be saved, with the picture that goes with it.</summary>
    public void Add(NewSignupAccount account, Guid participantRole)
    {
        var row = AccountRows.NewRow(account.Person, account.PasswordHash, users);
        NewAccountRow.Add(db, row, participantRole);
        if (account.Picture is { } picture)
            db.UserPictures.Add(new UserPictureEntity
            {
                UserId = row.Id,
                TenantId = row.TenantId,
                Data = picture,
                Version = PictureVersion.Of(picture),
                UpdatedAt = row.CreatedAt
            });
    }
}
