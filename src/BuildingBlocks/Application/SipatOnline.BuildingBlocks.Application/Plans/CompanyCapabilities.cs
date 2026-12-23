namespace SipatOnline.BuildingBlocks.Application.Plans;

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
    public static CompanyCapabilities Of(int plan) => For(PlanOf(plan));

    /// <summary>The plan of the number kept with the company; one that is no plan is the smallest one.</summary>
    public static CompanyPlan PlanOf(int plan) => Enum.IsDefined(typeof(CompanyPlan), plan) ? (CompanyPlan)plan : CompanyPlan.Bronze;
}
