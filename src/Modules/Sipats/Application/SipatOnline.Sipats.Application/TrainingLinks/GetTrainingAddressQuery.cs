namespace SipatOnline.Sipats.Application.TrainingLinks;

/// <summary>A training by its id alone, asked by whoever has its link.</summary>
public sealed record GetTrainingAddressQuery(Guid SipatEventId);
