namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>Who a route still answers once the company's last open day has passed.</summary>
public enum StillAnswers
{
    /// <summary>Anyone who could use it before, signed in or not.</summary>
    Everyone,

    /// <summary>Collaborators and coordinators: what is theirs for good.</summary>
    Collaborators,

    /// <summary>The administrators, who otherwise only read.</summary>
    Administrators,

    /// <summary>Nobody of the company: it closes with it, the administrators' reads included.</summary>
    NoOne
}
