namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>The plans sold on the site: they decide how much a company can personalize. The company sees its plan; only the operator changes it.</summary>
public enum CompanyPlan
{
    Bronze = 0,
    Prata = 1,
    Ouro = 2,
    Diamante = 3
}

/// <summary>What the plans of the site tell apart: each is a thing a company may or may not do by itself.</summary>
public enum PlanFeature
{
    /// <summary>Build its own training: the grid of videos, the days, the names, the cover and who it is for.</summary>
    Grid,

    /// <summary>Its logo, colors and banner on the portal.</summary>
    Branding,

    /// <summary>Its own certificate.</summary>
    Certificate,

    /// <summary>Quizzes and games, and the ranking they make.</summary>
    Games,

    /// <summary>Videos of the company itself.</summary>
    Videos,

    /// <summary>The comments under the videos.</summary>
    Comments,

    /// <summary>The chat between its people.</summary>
    Chat
}

/// <summary>The first plan that has each feature; every plan above has it too. The one place where the plans are told apart.</summary>
public static class PlanFeatures
{
    public static CompanyPlan From(PlanFeature feature) => feature switch
    {
        PlanFeature.Grid => CompanyPlan.Prata,
        PlanFeature.Branding or PlanFeature.Certificate => CompanyPlan.Ouro,
        _ => CompanyPlan.Diamante
    };

    public static bool Includes(CompanyPlan plan, PlanFeature feature) => plan >= From(feature);
}

/// <summary>
/// What a plan allows. On Bronze every training is the operation's, built for the company or taken ready: the company
/// sees it and changes nothing of it, and gets daily reports and the standard certificate. Silver builds its own training;
/// gold adds its own logo and colors and a personalized certificate; diamond adds the games and quizzes, the videos of the
/// company itself, the comments and the chat.
/// </summary>
public sealed record CompanyCapabilities(bool CustomizeGrid, bool CustomBranding, bool CustomCertificate, bool Quizzes, bool InternalVideos, bool Chat, bool Comments)
{
    public static CompanyCapabilities For(CompanyPlan plan) => new(
        PlanFeatures.Includes(plan, PlanFeature.Grid),
        PlanFeatures.Includes(plan, PlanFeature.Branding),
        PlanFeatures.Includes(plan, PlanFeature.Certificate),
        PlanFeatures.Includes(plan, PlanFeature.Games),
        PlanFeatures.Includes(plan, PlanFeature.Videos),
        // the chat between the people of the company: the plan has it, and the operation turns it on
        PlanFeatures.Includes(plan, PlanFeature.Chat),
        PlanFeatures.Includes(plan, PlanFeature.Comments));

    /// <summary>The same, from the plan as it is kept with the company.</summary>
    public static CompanyCapabilities Of(int plan) =>
        For(Enum.IsDefined(typeof(CompanyPlan), plan) ? (CompanyPlan)plan : CompanyPlan.Bronze);
}

public static class CompanyPlans
{
    public static bool TryParse(string? value, out CompanyPlan plan) =>
        Enum.TryParse(value, true, out plan) && Enum.IsDefined(plan);

    /// <summary>The description of a ready theme starts with "Opção 1", "Opção 2" or "Opção 3": these are the ready grades.</summary>
    public static bool IsReadyTheme(string? description) =>
        description is not null && System.Text.RegularExpressions.Regex.IsMatch(description, "^Opção [1-3](?: ·[^\\r\\n]*)?(?:\\r?\\n|$)");
}

/// <summary>The room a company has for the videos it sends itself (the plan with internal videos).</summary>
public static class CompanyVideoQuota
{
    /// <summary>20 GB, unless the operation set another for the company.</summary>
    public const long StandardBytes = 20L * 1024 * 1024 * 1024;

    public static long For(long? configured) => configured is > 0 ? configured.Value : StandardBytes;
}
