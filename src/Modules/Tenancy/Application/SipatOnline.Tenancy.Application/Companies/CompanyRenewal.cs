namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// One time a company was opened again: a renewal bought on the site (paid or let in, and not undone) or a closed company
/// that the operation gave a new last day.
/// </summary>
/// <param name="At">When it happened.</param>
/// <param name="Origin"><see cref="Site"/> or <see cref="Operation"/>.</param>
/// <param name="Until">The last open day it gave; null when the record does not say it.</param>
public sealed record CompanyRenewal(DateTimeOffset At, string Origin, DateOnly? Until)
{
    public const string Site = "site";

    public const string Operation = "operation";
}
