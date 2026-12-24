using SipatOnline.Learning.Application.Catalog.Covers;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <param name="File">None when no picture was sent.</param>
public sealed record SetCompanyTrainingCoverCommand(Guid CourseId, CoverFile? File);
