namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The card as the operation sees it: whose account it is, and the end of the token, to tell one from another.</summary>
public sealed record CardTermsView(string Merchant, string TokenEnd);
