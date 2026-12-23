using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>Who keeps the ready programs, and what makes one valid.</summary>
public sealed class SipatProgramRules(CatalogAccess access, ProgramDayRules days)
{
    public async Task<Result<CleanSipatProgram>> CleanAsync(SipatProgramDraft draft, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (draft.Title?.Trim() is not { Length: >= 1 and <= ProgramLimits.MaximumTitleLength } title) return SipatProgramErrors.TitleInvalid;
        var cleaned = await days.CleanAsync(draft.Days, cancellationToken);
        return cleaned.IsSuccess ? Result<CleanSipatProgram>.Success(new CleanSipatProgram(title, cleaned.Value)) : cleaned.Error;
    }
}
