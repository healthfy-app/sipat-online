using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// How far the signup goes, under <c>SipatOnline:SignupLimits</c>: what a company may open, and what one network address may
/// send in a minute.
/// </summary>
public sealed class SignupLimitOptions
{
    public const string SectionName = "SipatOnline:SignupLimits";

    /// <summary>The links a company may have.</summary>
    public int Links { get; set; } = 50;

    /// <summary>The people one link may be made for.</summary>
    public int PlacesOfLink { get; set; } = 20_000;

    /// <summary>
    /// How many forms one address may send by the login page. A whole auditorium behind one connection gets through, with the
    /// last ones sending again by themselves. What holds a program is not this, it is the end of the line
    /// (<see cref="SignupDoor.WaitingLimit"/>): this keeps it from taking the machine from who is watching the videos.
    /// </summary>
    public int DoorFormsPerMinute { get; set; } = 300;

    /// <summary>Past them the address is not answered until the minute ends, not even when it gets one right.</summary>
    public int RefusalsPerMinute { get; set; } = 30;

    public bool IsValid => Links > 0 && PlacesOfLink > 0 && DoorFormsPerMinute > 0 && RefusalsPerMinute > 0;
}
