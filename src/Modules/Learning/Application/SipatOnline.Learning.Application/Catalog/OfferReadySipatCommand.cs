namespace SipatOnline.Learning.Application.Catalog;

/// <param name="Ready">False stops offering it.</param>
public sealed record OfferReadySipatCommand(Guid CourseId, bool Ready);
