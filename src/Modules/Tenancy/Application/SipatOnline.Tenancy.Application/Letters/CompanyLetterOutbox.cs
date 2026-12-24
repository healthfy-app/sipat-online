using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>Keeps a letter and, when it is an e-mail, asks for it to leave, both or neither.</summary>
public sealed class CompanyLetterOutbox(ICompanyLetterStore letters, ISiteMailOutbox mails, IApplicationUnitOfWork unitOfWork)
{
    public async Task KeepAsync(CompanyLetter letter, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await letters.AddAsync(letter, cancellationToken);
        if (letter.Channel == LetterChannel.Email) await mails.AddAsync(SiteMailKind.CompanyLetter, letter.Id, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
