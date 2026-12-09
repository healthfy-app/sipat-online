namespace SipatOnline.Identity.Application.Accounts;

public sealed record DeletedAccounts(int Deleted, IReadOnlyList<KeptAccount> Kept);
