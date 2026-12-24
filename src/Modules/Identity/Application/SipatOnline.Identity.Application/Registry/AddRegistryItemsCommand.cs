using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

public sealed record AddRegistryItemsCommand(RegistryKind Kind, IReadOnlyList<string>? Names);
