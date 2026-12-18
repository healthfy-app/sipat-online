namespace SipatOnline.Learning.Application.Programs;

/// <param name="JustCreated">
/// The training was created in this same request and is being undone (a ready training that could not be taken): it is
/// not the company changing an old SIPAT, so the freeze of an ended training does not apply.
/// </param>
public sealed record DeleteProgramCommand(Guid SipatId, bool JustCreated = false);
