using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// Reads a whole sheet, line by line in its order, so each line sees what the lines before took. Nothing is saved: the
/// preview stops here, and the save writes what it planned.
/// </summary>
public sealed class ImportPlanner(ImportLineJudge judge, IPasswordRules passwords, TimeProvider clock)
{
    public async Task<ImportPlan> PlanAsync(IReadOnlyList<ImportRow> rows, ImportCompany company, bool createOnly)
    {
        var plan = new ImportPlan();
        var sheet = ImportSheet.Start(rows, company, createOnly, clock.GetUtcNow());
        foreach (var row in rows)
        {
            var outcome = await judge.JudgeAsync(row, company, sheet);
            switch (outcome)
            {
                case LineRefused refused:
                    plan.Refuse(row.Row, refused.Login, refused.Message);
                    continue;
                case LineUpdated updated:
                    plan.Update(updated, row.Row);
                    break;
                // the company has no place left for one more: the line says so, and the ones that fit go in
                case LineCreated created when company.Seats is { } seats && plan.Creates.Count >= seats.Room:
                    plan.Refuse(row.Row, created.Credential.Login, seats.Refusal);
                    continue;
                case LineCreated created:
                    plan.Create(created);
                    break;
            }

            if (outcome.SheetKey is { } sheetKey) sheet.FirstRowOf[sheetKey] = row.Row;
        }

        // a sheet sent again changes no one's password
        plan.PasswordsDiffer(passwords.Differ(
            plan.PendingPasswords.Select(change => new PasswordCheck(change.Person.PasswordHash, change.Password)).ToArray()));
        return plan;
    }
}
