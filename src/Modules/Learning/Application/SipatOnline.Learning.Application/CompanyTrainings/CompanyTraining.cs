namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>A training of a company, as whoever asks finds it from its content.</summary>
/// <param name="Status">Where it stands, by name.</param>
/// <param name="Own">False when it also reaches people who are not theirs.</param>
public sealed record CompanyTraining(Guid Id, Guid CompanyId, string Title, string Status, DateTimeOffset EndsAt, bool Own);
