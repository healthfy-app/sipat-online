using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>A game as a library shows it.</summary>
/// <param name="UsageCount">How many places use it: between the videos of the trainings and in the middle of them.</param>
/// <param name="CompanyName">Whose it is, when a company made it and the operation is looking.</param>
/// <param name="CanChange">Whether whoever asks may change it.</param>
public sealed record LibraryGameModule(GameModule Module, int UsageCount = 0, string? CompanyName = null, bool CanChange = true);
