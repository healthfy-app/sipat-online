namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the history of a company writes its signup: who asked to come in, what was decided, and what changed in the ways in.</summary>
public static class SignupAuditActions
{
    /// <summary>A request waits for someone of the company.</summary>
    public const string Received = "signup.request.received";

    /// <summary>Someone was let in at once by a direct link or door.</summary>
    public const string EnteredByLink = "signup.request.entered_by_link";

    /// <summary>Someone was let in at once by the HR list.</summary>
    public const string EnteredByList = "signup.request.entered_by_list";

    /// <summary>What someone of the company decided about who waits.</summary>
    public const string Approved = "signup.request.approved";
    public const string Refused = "signup.request.refused";

    /// <summary>"Não é da minha unidade": who waits is of no unit from now on.</summary>
    public const string NotOfUnit = "signup.request.not_of_unit";

    /// <summary>The name, the registration or the place was put right before the decision.</summary>
    public const string Corrected = "signup.request.corrected";

    /// <summary>The HR list: a sheet was added to it, it was emptied, or one line was taken out.</summary>
    public const string RosterChanged = "signup.roster.changed";
    public const string RosterCleared = "signup.roster.cleared";
    public const string RosterLineRemoved = "signup.roster.line_removed";

    public const string LinkCreated = "signup.link.created";
    public const string LinkChanged = "signup.link.changed";
    public const string LinkKeyChanged = "signup.link.key_changed";
    public const string LinkRemoved = "signup.link.removed";

    /// <summary>Someone looked at the wrong guesses, and the HR list lets in by itself again.</summary>
    public const string LinkTrusted = "signup.link.trusted";

    /// <summary>The door of the login page, changed by the operation inside the company, or turned on and off in the list of companies.</summary>
    public const string DoorChanged = "signup.door.changed";
    public const string DoorOpenedByOperation = "signup.door.opened_by_operation";
    public const string DoorClosedByOperation = "signup.door.closed_by_operation";
}
