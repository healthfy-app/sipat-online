using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the page is told what a form asks: <c>required</c>, <c>optional</c> or <c>none</c>.</summary>
public static class SignupFieldText
{
    public static string Of(SignupField field) => field switch
    {
        SignupField.Required => "required",
        SignupField.Optional => "optional",
        _ => "none"
    };
}
