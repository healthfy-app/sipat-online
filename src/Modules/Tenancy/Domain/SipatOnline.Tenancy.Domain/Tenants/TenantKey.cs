using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

public sealed record TenantKey
{
    public const int MaximumLength = 63;
    private static readonly HashSet<string> ReservedValues = new(StringComparer.Ordinal)
    {
        "api",
        "admin",
        "app",
        // the Aspire Dashboard page of the production (deploy/scripts/deploy-vm.sh, ASPIRE_HOST)
        "aspire",
        "videos",
        "www"
    };

    private TenantKey(string value) => Value = value;

    public string Value { get; }

    public static Result<TenantKey> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<TenantKey>.Failure(
                TenantErrors.KeyRequired);
        }

        var normalizedValue = value.Trim().ToLowerInvariant();
        if (normalizedValue.Length > MaximumLength ||
            normalizedValue.Any(character => !char.IsAsciiLetterLower(character) &&
                                             !char.IsAsciiDigit(character) &&
                                             character != '-'))
        {
            return Result<TenantKey>.Failure(
                TenantErrors.KeyMalformed);
        }

        if (!char.IsAsciiLetterOrDigit(normalizedValue[0]) ||
            !char.IsAsciiLetterOrDigit(normalizedValue[^1]) ||
            ReservedValues.Contains(normalizedValue))
        {
            return Result<TenantKey>.Failure(
                TenantErrors.KeyEdgesOrReserved);
        }

        return Result<TenantKey>.Success(new TenantKey(normalizedValue));
    }
}
