using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

public sealed record RemoveRegistryItemCommand(RegistryKind Kind, Guid Id);
