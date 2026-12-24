using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>A link between its row and what the application works with.</summary>
internal static class SignupLinkRows
{
    public static SignupLinkRecord ToRecord(SignupLinkEntity row) => new()
    {
        Id = row.Id,
        TenantId = new TenantId(row.TenantId),
        Name = row.Name,
        KeyHash = row.KeyHash,
        KeySealed = row.KeySealed,
        KeyChangedAt = row.KeyChangedAt,
        AtLogin = row.AtLogin,
        IsOpen = row.IsOpen,
        ExpiresAt = row.ExpiresAt,
        UsedCount = row.UsedCount,
        MaxPeople = row.MaxPeople,
        Misses = row.Misses,
        Gate = row.Gate,
        Instant = row.Instant,
        AskPlace = row.AskPlace,
        UnitId = row.UnitId,
        SectorId = row.SectorId,
        Registration = row.Registration,
        Email = row.Email,
        Phone = row.Phone,
        Picture = row.Picture,
        CreatedAt = row.CreatedAt,
        CreatedBy = row.CreatedBy
    };

    /// <summary>What the company may change of a link. Its id, company, door, places taken and creation never come from here.</summary>
    public static void CopyTo(SignupLinkRecord link, SignupLinkEntity row)
    {
        row.Name = link.Name;
        row.KeyHash = link.KeyHash;
        row.KeySealed = link.KeySealed;
        row.KeyChangedAt = link.KeyChangedAt;
        row.IsOpen = link.IsOpen;
        row.ExpiresAt = link.ExpiresAt;
        row.MaxPeople = link.MaxPeople;
        // who signs up is who counts the wrong guesses: the company only forgets them
        if (link.Misses == 0) row.Misses = 0;
        row.Gate = link.Gate;
        row.Instant = link.Instant;
        row.AskPlace = link.AskPlace;
        row.UnitId = link.UnitId;
        row.SectorId = link.SectorId;
        row.Registration = link.Registration;
        row.Email = link.Email;
        row.Phone = link.Phone;
        row.Picture = link.Picture;
    }

    public static SignupLinkEntity NewRow(SignupLinkRecord link)
    {
        var row = new SignupLinkEntity { Id = link.Id, TenantId = link.TenantId.Value, AtLogin = link.AtLogin, CreatedAt = link.CreatedAt, CreatedBy = link.CreatedBy };
        CopyTo(link, row);
        return row;
    }
}
