namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The switches of a company, in one place for the operation's "Funcionalidades" page: each one is changed where it
/// always was; this only reads them. The plan says what the company bought; a switch of a feature its plan lacks does nothing.
/// </summary>
public sealed record CompanyFeatures(
    Guid CompanyId,
    string Plan,
    bool Chat,
    bool Help,
    bool Comments,
    bool Ranking,
    bool Avatar3d,
    bool Draw);
