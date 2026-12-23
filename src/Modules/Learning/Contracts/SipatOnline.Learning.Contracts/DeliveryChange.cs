namespace SipatOnline.Learning.Contracts;

/// <summary>What a change of place did: days given, untouched days taken back, and the titles of the trainings someone received.</summary>
public sealed record DeliveryChange(int Given, int TakenBack, IReadOnlyList<string> Received);
