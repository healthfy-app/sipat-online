using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// The urn as it would be, unit by unit, for whoever is about to start a draw; whether they may draw the whole company in
/// one urn; and the days of the training, in order, for the draw to be put on one of them.
/// </summary>
public sealed record DrawPreview(bool WholeCompany, IReadOnlyList<DrawPreviewUnit> Units, IReadOnlyList<DrawDay> Days);
