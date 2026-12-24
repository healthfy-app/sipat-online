namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// What the platform keeps about a person: what they wrote goes whole, and what was counted or measured of them, as a number.
/// Named in Portuguese because it is handed to the person as it is.
/// </summary>
public sealed record PersonalData(
    DateTimeOffset GeradoEm,
    string? Empresa,
    PersonalRegistration Cadastro,
    bool FotoDePerfil,
    bool Avatar,
    DateTimeOffset? AvisoDoChatConfirmadoEm,
    DateTimeOffset? SilenciadoNoChatEm,
    PersonalTrainings Treinamentos,
    IReadOnlyList<PersonalMessage> MensagensDoChat,
    IReadOnlyList<PersonalComment> ComentariosNosVideos,
    PersonalLikes CurtidasNosVideos,
    IReadOnlyList<PersonalHelp> PedidosDeAjuda);
