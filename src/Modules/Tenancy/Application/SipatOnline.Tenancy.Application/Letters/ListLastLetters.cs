using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>When the operation last wrote to each company of its map.</summary>
public sealed class ListLastLetters(ICurrentActor actor, ITenantContext tenantContext, ICompanyLetterStore letters, ISiteMailDesk desk)
    : IUseCase<ListLastLettersQuery, LetterBook>
{
    public async Task<Result<LetterBook>> HandleAsync(ListLastLettersQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<LetterBook>.Failure(TenancyErrors.LetterForbidden);
        return Result<LetterBook>.Success(new LetterBook(desk.ChatAddress, await letters.LastAsync(cancellationToken)));
    }
}
