namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the saving of a request ended: saved, or not because the receipt or the login was taken at the same moment.</summary>
public enum SignupSaveOutcome
{
    Saved,
    ReceiptTaken,
    LoginTaken
}
