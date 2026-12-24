using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyLetterStore(PlatformDbContext db) : ICompanyLetterStore
{
    public async Task<LetterCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Tenants.Companies().AsNoTracking().Where(item => item.Id == id).Select(item => new LetterCompany(item.Name, true)).SingleOrDefaultAsync(cancellationToken)
        ?? await db.MarketCompanies.AsNoTracking().Where(item => item.Id == id).Select(item => new LetterCompany(item.Name, false)).SingleOrDefaultAsync(cancellationToken);

    public async Task AddAsync(CompanyLetter letter, CancellationToken cancellationToken)
    {
        db.CompanyLetters.Add(new CompanyLetterEntity
        {
            Id = letter.Id,
            WrittenAt = letter.WrittenAt,
            WrittenBy = letter.WrittenBy,
            CompanyId = letter.CompanyId,
            CompanyName = letter.CompanyName,
            IsClient = letter.IsClient,
            Channel = (int)letter.Channel,
            To = letter.To,
            Subject = letter.Subject,
            Text = letter.Text,
            Look = (int)letter.Look,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<CompanyLetter?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.CompanyLetters.AsNoTracking().Where(item => item.Id == id)
            .Select(item => new CompanyLetter(item.Id, item.WrittenAt, item.WrittenBy, item.CompanyId, item.CompanyName, item.IsClient,
                (LetterChannel)item.Channel, item.To, item.Subject, item.Text, (MailLook)item.Look))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LastLetter>> LastAsync(CancellationToken cancellationToken) =>
        await db.CompanyLetters.AsNoTracking()
            .GroupBy(item => item.CompanyId)
            .Select(letters => letters.OrderByDescending(item => item.WrittenAt)
                .Select(item => new LastLetter(item.CompanyId, item.WrittenAt, (LetterChannel)item.Channel, item.To)).First())
            .ToListAsync(cancellationToken);
}
