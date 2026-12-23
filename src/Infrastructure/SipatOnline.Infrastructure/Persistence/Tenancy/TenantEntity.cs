namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class TenantEntity
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? LogoReference { get; set; }

    public byte[]? PortalLogoData { get; set; }

    /// <summary>Banner exibido na entrada (login) do portal da empresa.</summary>
    public byte[]? PortalBannerData { get; set; }

    public string? PortalBannerContentType { get; set; }

    /// <summary>The start of the banner's hash, worked out by the database whenever the banner changes: the pages read it and never the picture.</summary>
    public string? PortalBannerVersion { get; private set; }

    public byte[]? CertificateLogoData { get; set; }

    public string? CertificateLogoContentType { get; set; }

    /// <summary>The certificate template in use (see CertificateTemplateEntity); null is the standard certificate.</summary>
    public Guid? CertificateTemplateId { get; set; }

    public string PrimaryColor { get; set; } = string.Empty;

    public string SecondaryColor { get; set; } = string.Empty;

    public string? CustomDomain { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive { get; set; }

    /// <summary>The plan the company bought (see <see cref="CompanyPlan"/>). Companies created before plans existed keep every feature.</summary>
    public int Plan { get; set; } = (int)CompanyPlan.Diamante;

    /// <summary>How many people may have access to the company, as it was sold; null is no limit. The operation changes it.</summary>
    public int? MaxPeople { get; set; }

    /// <summary>How much room the company has for the videos it sends, in bytes; null is the standard (see <see cref="SipatOnline.Learning.Domain.Catalog.CompanyVideoQuota"/>). The operation changes it.</summary>
    public long? VideoQuotaBytes { get; set; }

    /// <summary>When the company accepted the terms for sending its own videos; null until its first one.</summary>
    public DateTimeOffset? VideoTermsAcceptedAt { get; set; }

    /// <summary>The games ranking is closed to the participants (the company still sees it).</summary>
    public bool RankingHidden { get; set; }

    /// <summary>The participants do not see the dispute between sectors and units.</summary>
    public bool RankingGroupsHidden { get; set; }

    /// <summary>The ranking shows the others by their first name only.</summary>
    public bool RankingFirstNameOnly { get; set; }

    /// <summary>What the company tells the participants about the prize, under the ranking.</summary>
    public string? RankingPrize { get; set; }

    /// <summary>The operation turned the chat on for the company (its plan has to have it too). Starts off.</summary>
    public bool ChatEnabled { get; set; }

    /// <summary>The company turned off the comments under its videos. Starts on, in every plan.</summary>
    public bool CommentsDisabled { get; set; }

    /// <summary>The operation turned off, for this company, its people asking the administration for help in the chat. Starts on, in every plan.</summary>
    public bool HelpDisabled { get; set; }

    /// <summary>
    /// The operation turned the 3D character off for this company: each person's avatar is only its picture. Starts on, in
    /// every plan: the avatar is its picture first, and comes alive where the device draws it.
    /// </summary>
    public bool Avatar3dDisabled { get; set; }

    /// <summary>The operation turned on, for this company, the prize draw at the end of each training. Starts off.</summary>
    public bool DrawEnabled { get; set; }

    /// <summary>A company of the operation's own, to show or test the platform: it is not a client, so the operation's numbers leave it out.</summary>
    public bool IsDemo { get; set; }

    /// <summary>Where the company is: the IBGE code of its city, seven digits. Null until the operation says it.</summary>
    public int? CityCode { get; set; }

    /// <summary>How to reach the company, for the operation's map: an e-mail, a telephone, or both.</summary>
    public string? Contact { get; set; }

    public string? Address { get; set; }

    /// <summary>A company (0) or a partner that takes care of companies (1); see TenantKind.</summary>
    public int Kind { get; set; }

    /// <summary>The partner that takes care of this company; null for a direct sale, and always for a partner.</summary>
    public Guid? PartnerId { get; set; }

    /// <summary>The registration of the company or the partner: 14 characters, no punctuation.</summary>
    public string? Cnpj { get; set; }

    /// <summary>A partner that asked to be one on the site and waits for the operation to approve it; it is turned off meanwhile.</summary>
    public bool AwaitingApproval { get; set; }

    /// <summary>The last day the company is open, inclusive, in Brasília; null is no term (see CompanyAccess).</summary>
    public DateOnly? AccessUntil { get; set; }
}
