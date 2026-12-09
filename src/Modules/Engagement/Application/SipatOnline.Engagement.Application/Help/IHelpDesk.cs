using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The administration (or a coordinator) answering what the people of the company asked.</summary>
public interface IHelpDesk
{
    Task<Result<HelpDesk>> ListAsync(string? view, string? subject, string? search, int offset, CancellationToken token);

    Task<Result<HelpThread>> GetAsync(long id, CancellationToken token);

    Task<Result<HelpThread>> AnswerAsync(long id, string? text, CancellationToken token);

    Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token);
}
