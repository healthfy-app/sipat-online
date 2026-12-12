namespace SipatOnline.Identity.Application.Registry;

/// <summary><c>PeopleCount</c>: the collaborators with access that are in it.</summary>
public sealed record RegistryItem(Guid Id, string Name, bool IsActive, int PeopleCount);
