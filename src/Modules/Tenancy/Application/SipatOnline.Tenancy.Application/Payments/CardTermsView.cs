namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The card as the operation sees it: whose account it is, the end of the token, to tell one from another, and in how many months.</summary>
public sealed record CardTermsView(string Merchant, string TokenEnd, int Installments);
