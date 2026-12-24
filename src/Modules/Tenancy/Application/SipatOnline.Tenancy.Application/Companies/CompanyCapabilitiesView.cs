namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// What the company sees of its plan: the medal beside its logo, what it can do, its last open day and whether that
/// passed. The last two only draw the banner and the locks; the server decides on its own.
/// </summary>
public sealed record CompanyCapabilitiesView(
    bool CustomizeGrid,
    bool CustomBranding,
    bool CustomCertificate,
    bool Quizzes,
    bool InternalVideos,
    bool Chat,
    bool Comments,
    string Plan,
    DateOnly? AccessUntil,
    bool Closed)
{
    public static CompanyCapabilitiesView Of(CompanyPlan plan, DateOnly? accessUntil, bool closed)
    {
        var can = CompanyCapabilities.For(plan);
        return new(can.CustomizeGrid, can.CustomBranding, can.CustomCertificate, can.Quizzes, can.InternalVideos, can.Chat, can.Comments,
            plan.ToString(), accessUntil, closed);
    }
}
