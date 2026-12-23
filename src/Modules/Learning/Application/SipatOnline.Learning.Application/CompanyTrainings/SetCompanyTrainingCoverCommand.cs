using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

public sealed record SetCompanyTrainingCoverCommand(Guid CourseId, CoverFile File);
