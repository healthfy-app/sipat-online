namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// The door of the login page as the company sees it: whether it is open, what it asks and how many wait by it.
/// <c>Full</c>: as many as may wait at the same time are waiting, and nobody else asks by it until someone decides.
/// <c>Id</c> is null while nobody used or changed it.
/// </summary>
public sealed record SignupDoorView(Guid? Id, bool IsOpen, bool RosterOnly, bool AskPlace, string Registration, string Email, string Phone, string Picture, int Waiting, int UsedCount, bool Full,
    bool Direct);
