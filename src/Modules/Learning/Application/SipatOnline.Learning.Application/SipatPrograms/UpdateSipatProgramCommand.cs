namespace SipatOnline.Learning.Application.SipatPrograms;

public sealed record UpdateSipatProgramCommand(Guid ProgramId, SipatProgramDraft Program);
