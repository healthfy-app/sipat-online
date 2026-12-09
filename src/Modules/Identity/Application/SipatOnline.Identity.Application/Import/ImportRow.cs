namespace SipatOnline.Identity.Application.Import;

/// <summary>A line of the HR sheet. <c>Row</c> is its number in the sheet; a blank or missing cell means "not informed".</summary>
public sealed record ImportRow(int Row, string? Name, string? Login, string? RegistrationNumber, string? Email, string? Phone, string? Unit, string? Sector, string? Password);
