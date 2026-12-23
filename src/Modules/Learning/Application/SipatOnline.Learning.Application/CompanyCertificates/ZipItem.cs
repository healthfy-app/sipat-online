namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>A file of a .zip, open to be read once.</summary>
/// <param name="Name">Its path inside the .zip.</param>
public sealed record ZipItem(string Name, Stream Content);
