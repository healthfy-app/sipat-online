namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// Who has a registration number: someone of the company, or (<c>Person</c> null) someone new of line <c>Row</c>. Both are
/// null when two people already share it (data from before the import existed): then it belongs to no one in particular.
/// </summary>
public sealed record RegistrationOwner(ImportPerson? Person, int? Row);
