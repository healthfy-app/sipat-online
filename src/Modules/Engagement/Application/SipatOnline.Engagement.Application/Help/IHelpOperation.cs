using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The operation answering the support of every company, and reading what their people asked them.</summary>
public interface IHelpOperation
{
    Task<Result<HelpOperationDesk>> ListAsync(string? view, string? status, Guid? companyId, string? subject, string? search, int offset, CancellationToken token);

    Task<Result<HelpOperationAttention>> AttentionAsync(CancellationToken token);

    Task<Result<HelpThread>> GetAsync(long id, CancellationToken token);

    Task<Result<HelpThread>> AnswerAsync(long id, string? text, CancellationToken token);

    Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token);
}
