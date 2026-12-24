using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A day of a training ready to be delivered: the course it is delivered from, and its games as they are now, checked and frozen.</summary>
public sealed record PreparedDay(PlatformCourse Course, LearningContentSnapshot Content);
