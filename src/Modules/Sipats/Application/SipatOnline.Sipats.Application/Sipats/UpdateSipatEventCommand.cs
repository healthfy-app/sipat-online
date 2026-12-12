namespace SipatOnline.Sipats.Application.Sipats;

public sealed record UpdateSipatEventCommand(Guid SipatEventId, SipatEventDataRequest Data);
