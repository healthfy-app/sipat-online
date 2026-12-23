namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A subject area of the library (Alimentação, Postura...), kept by the operation. A training is in one at most.</summary>
public sealed record CourseCategory(Guid Id, string Name);
