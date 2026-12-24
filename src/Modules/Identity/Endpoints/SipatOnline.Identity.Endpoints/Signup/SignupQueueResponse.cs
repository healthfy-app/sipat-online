using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>A page of who waits, with the addresses of their pictures (<see cref="SignupQueue"/>).</summary>
public sealed record SignupQueueResponse(IReadOnlyList<SignupWaitingResponse> Items, int Total, int Clean, bool Listed)
{
    public static SignupQueueResponse Of(SignupQueue queue) => new([.. queue.Items.Select(SignupWaitingResponse.Of)], queue.Total, queue.Clean, queue.Listed);
}
