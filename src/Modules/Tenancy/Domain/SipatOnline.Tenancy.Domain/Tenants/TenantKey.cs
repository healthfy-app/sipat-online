using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>The address of a company or of a partner: the name before the platform's domain.</summary>
public sealed record TenantKey
{
    public const int MaximumLength = 63;

    /// <summary>The platform's own names, which no company takes. The site refuses the same ones (src/Site/src/lib/address.ts), and a test keeps the two equal.</summary>
    public static IReadOnlySet<string> Reserved { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "api",
        "admin",
        "app",
        // the Aspire Dashboard page of the production (deploy/scripts/deploy-vm.sh, ASPIRE_HOST)
        "aspire",
        // the operation's own portal
        "ops",
        "videos",
        "www"
    };

    private TenantKey(string value) => Value = value;

    public string Value { get; }

    /// <summary>An address to be taken: well formed, and none of the platform's own.</summary>
    public static Result<TenantKey> Create(string? value)
    {
        var key = Kept(value);
        return key.IsSuccess && Reserved.Contains(key.Value.Value) ? TenantErrors.KeyEdgesOrReserved : key;
    }

    /// <summary>An address somebody already has. A name the platform reserves later is not taken away from who has it.</summary>
    public static Result<TenantKey> Kept(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return TenantErrors.KeyRequired;

        var key = value.Trim().ToLowerInvariant();
        if (key.Length > MaximumLength || key.Any(character => !char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character) && character != '-'))
            return TenantErrors.KeyMalformed;
        if (key[0] == '-' || key[^1] == '-') return TenantErrors.KeyEdgesOrReserved;

        return Result<TenantKey>.Success(new TenantKey(key));
    }

    /// <summary>
    /// What is left in the place of an address given back, for somebody else to take it: the same name, marked, with the end
    /// of the id of whose it was, so that two given back never meet.
    /// </summary>
    public TenantKey GivenBack(TenantId holder)
    {
        var mark = $"-recusado-{holder.Value.ToString("N")[^8..]}";
        return new TenantKey(Value[..Math.Min(Value.Length, MaximumLength - mark.Length)] + mark);
    }
}
