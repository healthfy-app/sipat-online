namespace SipatOnline.Learning.Application.Draws;

/// <summary>The urn as it would be, unit by unit, for whoever is about to start a draw; whether they may draw the whole company in one urn.</summary>
public sealed record DrawPreview(bool WholeCompany, IReadOnlyList<DrawPreviewUnit> Units);
