using SipatOnline.Learning.Application.Programs.Weeks;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The trainings as they are listed.</summary>
public interface IProgramQueries
{
    /// <summary>Every company's training with its company and where it stands.</summary>
    Task<IReadOnlyList<SipatWeekInfo>> WeeksAsync(CancellationToken cancellationToken);

    /// <summary>The assuntos of the operation (of no company), each with whether it is published and its videos; nothing else of them.</summary>
    Task<IReadOnlyList<SubjectVideos>> OperationSubjectsAsync(CancellationToken cancellationToken);

    /// <summary>The trainings of the company of the address whoever asks sees, with what their cards show.</summary>
    Task<IReadOnlyList<ProgramSummaryRow>> SummariesAsync(CancellationToken cancellationToken);
}
