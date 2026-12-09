namespace SipatOnline.Identity.Application.Profile;

/// <summary>What the platform keeps about a person. Named in Portuguese because it is handed to the person as it is.</summary>
public sealed record PersonalData(
    DateTimeOffset GeradoEm,
    string? Empresa,
    PersonalRegistration Cadastro,
    bool FotoDePerfil,
    DateTimeOffset? AvisoDoChatConfirmadoEm,
    PersonalTrainings Treinamentos,
    IReadOnlyList<PersonalMessage> MensagensDoChat,
    IReadOnlyList<PersonalComment> ComentariosNosVideos,
    PersonalLikes CurtidasNosVideos,
    IReadOnlyList<PersonalHelp> PedidosDeAjuda);
