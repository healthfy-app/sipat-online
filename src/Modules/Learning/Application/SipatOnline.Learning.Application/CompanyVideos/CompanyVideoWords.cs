namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>What the history says of a company's own videos.</summary>
public static class CompanyVideoWords
{
    /// <summary>The room the operation gave: "50 GB", or the standard one.</summary>
    public static string Room(int? gigabytes) => gigabytes is { } room ? $"{room} GB" : "padrão";
}
