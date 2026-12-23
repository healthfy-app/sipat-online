namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The bytes of a company's own videos and the room it was given (null: the standard room).</summary>
public sealed record CompanyVideoRoom(long UsedBytes, long? QuotaBytes);
