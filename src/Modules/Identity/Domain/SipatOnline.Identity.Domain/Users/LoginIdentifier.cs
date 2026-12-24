using System.Text;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Users;

public sealed record LoginIdentifier
{
    public const int MaximumLength = 128;

    private LoginIdentifier(string value, string normalizedValue)
    {
        Value = value;
        NormalizedValue = normalizedValue;
    }

    public string Value { get; }

    public string NormalizedValue { get; }

    public static Result<LoginIdentifier> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<LoginIdentifier>.Failure(
                UserErrors.LoginRequired);
        }

        var trimmedValue = value.Trim();
        if (trimmedValue.Any(char.IsControl))
        {
            return Result<LoginIdentifier>.Failure(
                UserErrors.LoginInvalid);
        }

        var normalizedValue = trimmedValue.Normalize(NormalizationForm.FormKC).ToUpperInvariant();
        // both are kept, and an accent typed apart from its letter makes the one written longer than the one compared
        if (trimmedValue.Length > MaximumLength || normalizedValue.Length > MaximumLength)
        {
            return Result<LoginIdentifier>.Failure(
                UserErrors.LoginTooLong);
        }

        return Result<LoginIdentifier>.Success(
            new LoginIdentifier(trimmedValue, normalizedValue));
    }
}
