namespace SipatOnline.Learning.Application.Distribution;

public sealed record ApplyProgramCommand(Guid CompanyId, Guid SipatId, Guid ProgramId);
