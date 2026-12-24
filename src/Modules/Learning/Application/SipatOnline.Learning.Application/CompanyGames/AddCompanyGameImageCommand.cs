namespace SipatOnline.Learning.Application.CompanyGames;

/// <param name="Picture">None when nothing was sent, or something too large to be read.</param>
public sealed record AddCompanyGameImageCommand(byte[]? Picture);
