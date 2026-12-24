namespace SipatOnline.Sipats.Domain.Sipats;

/// <summary>What a training says of itself, as whoever makes it wrote it or as it was kept: its name, what it is about and when it runs. <see cref="SipatEvent"/> checks it.</summary>
public sealed record SipatEventData(string? Title, string? Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
