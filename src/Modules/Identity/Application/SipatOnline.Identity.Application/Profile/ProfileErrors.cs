using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>Every refusal about one's own profile: the picture and the character.</summary>
public static class ProfileErrors
{
    private const string TooFastMessage = "Muitas trocas em pouco tempo. Espere um minuto.";

    public static DomainError SignInToChangePicture { get; } = new("picture.change.signed_out", "Entre de novo para trocar a foto.", ErrorKind.Forbidden);
    public static DomainError SignInToRemovePicture { get; } = new("picture.remove.signed_out", "Entre de novo para remover a foto.", ErrorKind.Forbidden);
    public static DomainError NotYourPicture { get; } =
        new("picture.forbidden", "Só a administração da empresa remove a foto de outra pessoa.", ErrorKind.Forbidden);
    public static DomainError PictureTooFast { get; } = new("picture.too_fast", TooFastMessage, ErrorKind.TooManyRequests);
    public static DomainError UnreadablePicture { get; } = new("picture.unreadable", "O arquivo da foto não é válido.");
    public static DomainError NotAJpeg { get; } = new("picture.invalid", $"Envie uma foto em JPEG de até {SizeWords.Of(JpegPicture.MaximumBytes)}.");
    public static DomainError NoPicture { get; } = new("picture.none", "A foto não foi encontrada.", ErrorKind.NotFound);
    public static DomainError SignInToChangeAvatar { get; } = new("avatar.forbidden", "Entre de novo para trocar o avatar.", ErrorKind.Forbidden);
    public static DomainError UnknownLook { get; } = new("avatar.invalid", "Escolha um dos personagens da lista.");
    public static DomainError AvatarTooFast { get; } = new("avatar.too_fast", TooFastMessage, ErrorKind.TooManyRequests);
}
