namespace SipatOnline.Identity.Application.Profile;

/// <summary>The person's record in the company, as it is handed to them.</summary>
public sealed record PersonalRegistration(
    string Nome,
    string Login,
    string? Matricula,
    string? Email,
    string? Telefone,
    string? Unidade,
    string? Setor,
    DateTimeOffset CriadoEm,
    IReadOnlyList<string>? Coordena = null);
