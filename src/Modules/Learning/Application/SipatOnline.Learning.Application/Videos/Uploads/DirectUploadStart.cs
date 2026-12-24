namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>How the operator sends a video: <c>direct</c> with a ticket, or the API's <c>multipart</c> form.</summary>
public sealed record DirectUploadStart(string Mode, DirectUploadTicket? Ticket)
{
    public const string Direct = "direct";
    public const string Multipart = "multipart";
}
