using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Saves the days of a template, built on the same board a company uses, with its dates, its limit date and whether
/// the days open each on its own (not said: as it was). A template belongs to no company, so no plan limits it.
/// </summary>
public sealed class SaveTemplateDays(
    IProgramContents contents,
    ProgramRules rules,
    IProgramDays programDays,
    ProgramAccess access,
    ProgramAudit audit) : IUseCase<SaveTemplateDaysCommand, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(SaveTemplateDaysCommand command, CancellationToken cancellationToken)
    {
        var template = await contents.FindAsync(command.CourseId, template: true, cancellationToken);
        if (template is null) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
        var cleaned = await rules.CleanTemplateAsync(command.Days, cancellationToken);
        if (!cleaned.IsSuccess) return cleaned;
        if (await rules.RepeatedAsync(cleaned.Value, cancellationToken) is { } repeated)
            return Result<IReadOnlyList<ProgramDay>>.Failure(repeated);

        var limit = ProgramRules.Limit(cleaned.Value, command.EndsOn);
        if (!limit.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(limit.Error);
        await programDays.WriteAsync(command.CourseId, cleaned.Value, cancellationToken);
        contents.SetSchedule(command.CourseId, command.EndsOn, command.OpensByDay ?? template.OpensByDay);
        await programDays.SaveAsync(cancellationToken);
        await audit.WriteAsync(access.AuditTenant, "learning.template.days_saved", "platform_course", command.CourseId, cancellationToken);
        return Result<IReadOnlyList<ProgramDay>>.Success(await programDays.ReadAsync(command.CourseId, cancellationToken));
    }
}
