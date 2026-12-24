using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Domain.Certificates;

/// <summary>
/// When a training gives its certificate, and what the certificate says of it. A training counts each of its contents
/// (a day, a course) as done when every video that counts was watched; extras never count, neither their duration nor
/// whether they were watched.
/// </summary>
public static class CertificateRules
{
    /// <summary>What a video of the sample library is made from, in development: its certificate says it is a demonstration.</summary>
    public const string DemonstrationReference = "development:";

    /// <summary>A draft or cancelled training has nothing to certify, unless a certificate was already issued for it.</summary>
    public static bool HasNothingToCertify(bool issued, bool published) => !issued && !published;

    /// <summary>A content is done when it has videos that count and every one of them was watched.</summary>
    public static bool IsDone(IEnumerable<(bool IsBonus, bool IsCompleted)> lessons)
    {
        var counted = lessons.Where(lesson => !lesson.IsBonus).ToArray();
        return DayProgress.IsDone(counted.Length, counted.Count(lesson => lesson.IsCompleted));
    }

    /// <summary>The time the certificate gives: the videos that count, extras left out.</summary>
    public static long Duration(IEnumerable<(bool IsBonus, long Milliseconds)> lessons) =>
        lessons.Where(lesson => !lesson.IsBonus).Sum(lesson => lesson.Milliseconds);

    /// <summary>A video of the sample library makes the certificate a demonstration.</summary>
    public static bool IsDemonstration(IEnumerable<string> providerReferences) =>
        providerReferences.Any(reference => reference.StartsWith(DemonstrationReference, StringComparison.Ordinal));

    /// <summary>Every content done, with time to certify, in a training that is out.</summary>
    public static bool IsEligible(int contents, int done, long durationMilliseconds, bool published) =>
        contents > 0 && done == contents && durationMilliseconds > 0 && published;

    /// <summary>The contents of the training as the certificate lists them: in the order the participant saw them, once each.</summary>
    public static IReadOnlyList<string> Contents(IEnumerable<(int? DayPosition, DateOnly? DayDate, int? CoursePosition, string Title)> contents) =>
        contents.OrderBy(item => item.DayPosition ?? int.MaxValue).ThenBy(item => item.DayDate)
            .ThenBy(item => item.CoursePosition ?? int.MaxValue).ThenBy(item => item.Title, StringComparer.Ordinal)
            .Select(item => item.Title.Trim()).Where(title => title.Length > 0).Distinct().ToArray();
}
