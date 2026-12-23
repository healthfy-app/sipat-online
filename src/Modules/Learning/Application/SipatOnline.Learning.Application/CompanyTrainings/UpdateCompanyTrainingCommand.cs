namespace SipatOnline.Learning.Application.CompanyTrainings;

public sealed record UpdateCompanyTrainingCommand(Guid CourseId, string? Title, string? Description);
