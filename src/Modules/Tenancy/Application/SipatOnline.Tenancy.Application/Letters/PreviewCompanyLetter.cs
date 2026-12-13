using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>The operator sees the e-mail before it leaves, drawn by the same hand that sends it. Nothing is kept and nothing leaves.</summary>
public sealed class PreviewCompanyLetter(ICurrentActor actor, ITenantContext tenantContext, ISiteMailDesk desk, IMailDrawing drawing, TimeProvider clock)
    : IUseCase<PreviewCompanyLetterQuery, CompanyLetterPage>
{
    public Task<Result<CompanyLetterPage>> HandleAsync(PreviewCompanyLetterQuery query, CancellationToken cancellationToken) => Task.FromResult(Draw(query.Draft));

    private Result<CompanyLetterPage> Draw(CompanyLetterDraft draft)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<CompanyLetterPage>.Failure(TenancyErrors.LetterForbidden);

        var letter = CompanyLetterRules.Check(draft with { Channel = nameof(LetterChannel.Email) }, string.Empty, clock.GetUtcNow());
        return letter.IsSuccess
            ? Result<CompanyLetterPage>.Success(new CompanyLetterPage(drawing.Draw(CompanyLetterWriter.Write(letter.Value, desk))))
            : Result<CompanyLetterPage>.Failure(letter.Error);
    }
}
