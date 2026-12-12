namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Writes sheets of text as a spreadsheet file.</summary>
public interface IChatSpreadsheet
{
    byte[] Write(params ChatSheet[] sheets);
}
