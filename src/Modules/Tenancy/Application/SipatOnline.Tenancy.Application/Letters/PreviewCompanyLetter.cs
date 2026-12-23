using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>The operator sees the e-mail before it leaves, drawn by the same hand that sends it. Nothing is kept and nothing leaves.</summary>
public sealed class PreviewCompanyLetter(
    ICurrentActor actor, ITenantContext tenantContext, ICompanyLetterStore letters, ISiteMailDesk desk, IMailDrawing drawing, TimeProvider clock)
    : IUseCase<PreviewCompanyLetterQuery, CompanyLetterPage>
{
    public async Task<Result<CompanyLetterPage>> HandleAsync(PreviewCompanyLetterQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return TenancyErrors.LetterForbidden;
        if (await letters.CompanyAsync(query.Draft.CompanyId, cancellationToken) is not { } company) return TenancyErrors.LetterCompanyNotFound;

        return CompanyLetterRules.Check(query.Draft with { Channel = nameof(LetterChannel.Email) }, company, string.Empty, clock.GetUtcNow())
            .Map(letter => new CompanyLetterPage(drawing.Draw(CompanyLetterWriter.Write(letter, desk))));
    }
}
