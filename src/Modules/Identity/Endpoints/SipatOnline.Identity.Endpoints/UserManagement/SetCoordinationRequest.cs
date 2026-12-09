namespace SipatOnline.Identity.Endpoints.UserManagement;

public sealed record SetCoordinationRequest(IReadOnlyList<Guid>? UnitIds);
