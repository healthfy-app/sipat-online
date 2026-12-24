using Microsoft.EntityFrameworkCore.Query;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>A request between its row and what the desk works with.</summary>
internal static class SignupRequestRows
{
    public static SignupDeskRequest ToDesk(SignupRequestEntity row) => new()
    {
        Id = row.Id,
        LinkId = row.LinkId,
        Name = row.Name,
        NameKey = row.NameKey,
        Registration = row.RegistrationNumber,
        Email = row.Email,
        Phone = row.Phone,
        UnitId = row.UnitId,
        SectorId = row.SectorId,
        Login = row.Login,
        NormalizedLogin = row.NormalizedLogin,
        LoginGenerated = row.LoginGenerated,
        PasswordHash = row.PasswordHash,
        Picture = row.Picture,
        PictureVersion = row.PictureVersion,
        CreatedAt = row.CreatedAt
    };

    /// <summary>What someone of the company may put right in a request.</summary>
    public static void Correct(SignupDeskRequest request, SignupRequestEntity row)
    {
        row.Name = request.Name;
        row.NameKey = request.NameKey;
        row.RegistrationNumber = request.Registration;
        row.Login = request.Login;
        row.NormalizedLogin = request.NormalizedLogin;
        row.LoginGenerated = request.LoginGenerated;
        row.UnitId = request.UnitId;
        row.SectorId = request.SectorId;
    }

    /// <summary>Takes what identifies the person out of the requests.</summary>
    public static void Forget(UpdateSettersBuilder<SignupRequestEntity> set) => set
        .SetProperty(row => row.Name, string.Empty)
        .SetProperty(row => row.NameKey, string.Empty)
        .SetProperty(row => row.RegistrationNumber, (string?)null)
        .SetProperty(row => row.Email, (string?)null)
        .SetProperty(row => row.Phone, (string?)null)
        .SetProperty(row => row.UnitId, (Guid?)null)
        .SetProperty(row => row.SectorId, (Guid?)null)
        .SetProperty(row => row.Login, string.Empty)
        .SetProperty(row => row.NormalizedLogin, string.Empty)
        .SetProperty(row => row.PasswordHash, (string?)null)
        .SetProperty(row => row.Picture, (byte[]?)null)
        .SetProperty(row => row.PictureVersion, (string?)null);
}
