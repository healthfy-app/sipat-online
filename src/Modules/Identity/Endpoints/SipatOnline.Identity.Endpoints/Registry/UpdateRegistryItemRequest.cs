namespace SipatOnline.Identity.Endpoints.Registry;

public sealed record UpdateRegistryItemRequest(string? Name, bool? IsActive);
