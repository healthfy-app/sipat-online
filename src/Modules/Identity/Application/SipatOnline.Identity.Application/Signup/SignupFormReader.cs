using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The form as the server understands it; nothing the page checked is taken for granted.</summary>
public sealed class SignupFormReader(ISignupDirectory directory)
{
    private const int MaximumEmailLength = 256;

    public async Task<Result<SignupPerson>> ReadAsync(RegisterSignupCommand form, SignupLinkState link, CancellationToken cancellationToken)
    {
        static Result<SignupPerson> Wrong(DomainError error) => Result<SignupPerson>.Failure(error);

        if (SignupName.Clean(form.Name) is not { } name) return Wrong(SignupErrors.NameInvalid);

        var number = ProfileText.RegistrationNumber(link.Registration == SignupField.None ? null : form.Registration);
        if (!number.IsSuccess) return Wrong(SignupErrors.LoginInvalid);
        if (number.Value.Value is null && link.Registration == SignupField.Required) return Wrong(SignupErrors.LoginMissing);

        var email = ProfileText.Email(link.Email == SignupField.None ? null : form.Email);
        if (!email.IsSuccess || email.Value.Value is { Length: > MaximumEmailLength }) return Wrong(SignupErrors.EmailInvalid);
        if (email.Value.Value is null && link.Email == SignupField.Required) return Wrong(SignupErrors.EmailMissing);

        var phone = ProfileText.Phone(link.Phone == SignupField.None ? null : form.Phone);
        if (!phone.IsSuccess) return Wrong(SignupErrors.PhoneInvalid(phone.Error.Message));
        if (phone.Value.Value is null && link.Phone == SignupField.Required) return Wrong(SignupErrors.PhoneMissing);

        byte[]? picture = null;
        if (link.Picture != SignupField.None && !string.IsNullOrEmpty(form.PictureBase64))
        {
            try { picture = JpegPicture.Clean(Convert.FromBase64String(form.PictureBase64)); }
            catch (FormatException) { picture = null; }
            if (picture is null) return Wrong(SignupErrors.PictureUnreadable);
        }

        if (picture is null && link.Picture == SignupField.Required) return Wrong(SignupErrors.PictureMissing);

        // a unit and a sector of this company, and the sector one of that unit: never what came, if it is not on the list
        var units = await directory.UnitsForAsync(link, cancellationToken);
        var unitId = link.UnitId ?? form.UnitId;
        var unit = units.FirstOrDefault(item => item.Id == unitId);
        if (units.Count > 0 && unit is null) return Wrong(SignupErrors.UnitMissing);
        var sectorId = link.SectorId;
        if (sectorId is null && unit is { Sectors.Count: > 0 })
        {
            if (unit.Sectors.All(item => item.Id != form.SectorId)) return Wrong(SignupErrors.SectorMissing);
            sectorId = form.SectorId;
        }

        return Result<SignupPerson>.Success(new SignupPerson(name, number.Value.Value, email.Value.Value, phone.Value.Value, unit?.Id, sectorId, picture));
    }
}
