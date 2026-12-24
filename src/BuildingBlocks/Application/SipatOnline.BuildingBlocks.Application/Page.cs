namespace SipatOnline.BuildingBlocks.Application;

/// <summary>A stretch of a list too long to come whole, and how many there are in all, for the screen to say where it is.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int Offset, int Limit, int TotalCount);
