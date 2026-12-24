using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>
/// Saves the days of a template, built on the same board a company uses, with its dates, its limit date and whether
/// the days open each on its own (not said: as it was). A template belongs to no company, so no plan limits it.
/// </summary>
public sealed class SaveTemplateDays(
    IProgramContents contents,
    ProgramRules rules,
    DayBoard board,
    AuditedChange change,
    AuditLines lines) : IUseCase<SaveTemplateDaysCommand, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(SaveTemplateDaysCommand command, CancellationToken cancellationToken)
    {
        if (await contents.FindTemplateAsync(command.CourseId, cancellationToken) is null) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
        var cleaned = await rules.CleanTemplateAsync(command.Days, cancellationToken);
        if (!cleaned.IsSuccess) return cleaned;
        if (await rules.RepeatedAsync(cleaned.Value, cancellationToken) is { } repeated)
            return Result<IReadOnlyList<ProgramDay>>.Failure(repeated);

        var limit = ProgramRules.Limit(cleaned.Value, command.EndsOn);
        if (!limit.IsSuccess) return Result<IReadOnlyList<ProgramDay>>.Failure(limit.Error);
        var written = await change.RunAsync(
            async token =>
            {
                // asked for once the template is held: what this save says nothing of stays as the last person left it
                await board.HoldAsync(command.CourseId, token);
                if (await contents.FindTemplateAsync(command.CourseId, token) is not { } template) return ProgramErrors.NotFound;
                var opensByDay = command.OpensByDay ?? template.OpensByDay;
                var changed = await board.WriteAsync(command.CourseId, cleaned.Value, token);
                await contents.SetScheduleAsync(command.CourseId, command.EndsOn, opensByDay, token);
                return Result<bool>.Success(changed || (command.EndsOn, opensByDay) != (template.EndsOn, template.OpensByDay));
            },
            changed => changed
                ? [lines.Here("learning.template.days_saved", "platform_course", command.CourseId, ProgramWords.Of(cleaned.Value))]
                : [],
            cancellationToken);
        return written.IsSuccess
            ? Result<IReadOnlyList<ProgramDay>>.Success(await board.ReadAsync(command.CourseId, cancellationToken))
            : Result<IReadOnlyList<ProgramDay>>.Failure(written.Error);
    }
}
