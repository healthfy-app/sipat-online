using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Profile;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The form as the server understands it; nothing the page checked is taken for granted.</summary>
public sealed class SignupFormReader(ISignupDirectory directory)
{
    public async Task<Result<SignupPerson>> ReadAsync(RegisterSignupCommand form, SignupLinkRecord link, CancellationToken cancellationToken)
    {
        if (SignupName.Clean(form.Name) is not { } name) return SignupErrors.NameInvalid;

        var registration = Asked(link.Registration, form.Registration, ProfileText.RegistrationNumber, _ => SignupErrors.LoginInvalid, SignupErrors.LoginMissing);
        if (!registration.IsSuccess) return registration.Error;
        var email = Asked(link.Email, form.Email, ProfileText.Email, _ => SignupErrors.EmailInvalid, SignupErrors.EmailMissing);
        if (!email.IsSuccess) return email.Error;
        var phone = Asked(link.Phone, form.Phone, ProfileText.Phone, why => SignupErrors.PhoneInvalid(why.Message), SignupErrors.PhoneMissing);
        if (!phone.IsSuccess) return phone.Error;

        var sent = link.Picture != SignupField.None && !string.IsNullOrEmpty(form.PictureBase64);
        var picture = sent ? Picture(form.PictureBase64!) : null;
        if (picture is null && sent) return SignupErrors.PictureUnreadable;
        if (picture is null && link.Picture == SignupField.Required) return SignupErrors.PictureMissing;

        var place = await PlaceAsync(form, link, cancellationToken);
        return place.Map(chosen => new SignupPerson(
            name, registration.Value.Value, email.Value.Value, phone.Value.Value, chosen.UnitId, chosen.SectorId, picture));
    }

    /// <summary>One field as the link asks for it: not even read when it is not asked, and refused empty when it has to be given.</summary>
    private static Result<OptionalText> Asked(
        SignupField asked, string? typed, Func<string?, Result<OptionalText>> read, Func<DomainError, DomainError> invalid, DomainError missing)
    {
        var field = read(asked == SignupField.None ? null : typed);
        if (!field.IsSuccess) return invalid(field.Error);
        return field.Value.Value is null && asked == SignupField.Required ? missing : field;
    }

    /// <summary>The picture as it is kept, or null when it cannot be read.</summary>
    private static byte[]? Picture(string base64)
    {
        try { return JpegPicture.Clean(Convert.FromBase64String(base64)); }
        catch (FormatException) { return null; }
    }

    /// <summary>A unit and a sector of this company, and the sector one of that unit: never what came, if it is not on the list.</summary>
    private async Task<Result<(Guid? UnitId, Guid? SectorId)>> PlaceAsync(
        RegisterSignupCommand form, SignupLinkRecord link, CancellationToken cancellationToken)
    {
        var offer = await SignupOffer.OfAsync(directory, link, cancellationToken);
        var unit = offer.Unit ?? offer.Units.FirstOrDefault(item => item.Id == form.UnitId);
        if (offer.Units.Count > 0 && unit is null) return SignupErrors.UnitMissing;
        var sectorId = offer.Sector?.Id;
        if (sectorId is null && unit is { Sectors.Count: > 0 })
        {
            if (unit.Sectors.All(item => item.Id != form.SectorId)) return SignupErrors.SectorMissing;
            sectorId = form.SectorId;
        }

        return Result<(Guid? UnitId, Guid? SectorId)>.Success((unit?.Id, sectorId));
    }
}
