using System.Reflection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning;

/// <summary>
/// What kind each refusal of Learning is, and so the status its route answers: the pages tell "it is gone" from "you may
/// not" by it. Whatever is not named here is a request filled in wrong (400).
/// </summary>
public sealed class LearningRefusalKindTests
{
    private static readonly Dictionary<ErrorKind, string[]> Named = new()
    {
        [ErrorKind.Forbidden] =
        [
            "ActivityErrors.NotAllowed", "AudienceErrors.OutOfReach", "CatalogErrors.Forbidden", "CertificateErrors.NotAllowed",
            "CertificateLogoErrors.PlanRequired", "CompanyVideoErrors.PlanRequired",
            "DistributionErrors.OperationOnly", "DrawErrors.Forbidden", "DrawErrors.Off", "DrawErrors.UnitsOutOfReach", "LearningErrors.NotAdministrator",
            "LearningErrors.NotParticipant", "LearningErrors.ParticipantUnknown", "LearningErrors.ReportForbidden",
            "LessonMediaErrors.ParticipantUnknown", "PlaybackQualityErrors.Forbidden", "ProgramErrors.WeekForbidden",
        ],
        [ErrorKind.NotFound] =
        [
            "ActivityErrors.DayNotFound", "CaptionErrors.LanguageUnknown", "CaptionErrors.NotMade", "CaptionErrors.VideoNotReady",
            "CatalogErrors.CourseNotFound", "CatalogErrors.CoverNotFound", "CatalogErrors.ListedVideoNotFound",
            "CertificateErrors.NotFound", "CertificateErrors.TrainingNotFound", "CertificateLogoErrors.NotSent", "CertificateTemplateErrors.NotFound",
            "CompanyCertificateErrors.NothingToDownload", "CompanyVideoErrors.CompanyNotFound", "CompanyVideoErrors.UploadNotFound",
            "CoverErrors.NotSent",
            "DistributionErrors.CompanyNotFound", "DistributionErrors.ProgramNotFound", "DistributionErrors.TrainingNotPublished",
            "DrawErrors.NotFound", "DrawErrors.TrainingNotFound",
            "GameErrors.ModuleNotFound", "GameErrors.VideoNotInTraining", "LearningErrors.AssignedTrackNotFound", "LearningErrors.LessonNotFound",
            "LearningErrors.ParticipantNotFound", "LearningErrors.ReportedPersonNotFound", "LearningErrors.SipatNotFound", "LearningErrors.TrackNotFound",
            "LessonMediaErrors.LessonNotFound", "LessonMediaErrors.NoPicture", "PlaybackQualityErrors.CompanyNotFound",
            "PlaybackQualityErrors.TrainingNotFound", "ProgramErrors.NotFound", "SipatProgramErrors.GameNotFound", "SipatProgramErrors.NotFound",
            "SipatProgramErrors.VideoNotFound", "VideoErrors.FileNotMade", "VideoErrors.NotFound", "VideoErrors.PictureNotFound",
            "VideoErrors.UploadNotFound",
        ],
        [ErrorKind.Conflict] =
        [
            "ActivityErrors.Stale", "CertificateErrors.Busy", "CertificateErrors.Changed", "CertificateErrors.Pending", "CompanyVideoErrors.LinkTaken",
            "CompanyVideoErrors.QuotaExceeded", "CompanyVideoErrors.TermsRequired", "CompanyVideoErrors.TermsRequiredOfAdministrator",
            "DrawErrors.AlreadyDrawn", "DrawErrors.Busy", "DrawErrors.Closed", "DrawErrors.EmptyPool", "DrawErrors.RoundInvalid", "DrawErrors.RoundNotEmpty",
            "DrawErrors.ScheduleDrawn", "DrawErrors.ScheduleFull", "DrawErrors.Unfinished",
            "GameErrors.ExternalNoCheckpoints", "LearningErrors.AssignmentExists", "LearningErrors.DayClosed", "LearningErrors.DraftExists",
            "LearningErrors.DraftNotFound",
            "LearningErrors.PublishedRevisionNotFound", "LearningErrors.TrackNotPublished", "LearningTrackRevisionErrors.AlreadyPublished",
            "LearningTrackRevisionErrors.Immutable", "ProgramErrors.Cancelled", "ProgramErrors.Finished", "ProgramErrors.Started", "VideoErrors.Failed",
            "VideoErrors.InUse", "VideoErrors.Processing", "VideoErrors.UploadAlreadyCompleted",
        ],
        [ErrorKind.TooLarge] = ["CertificateLogoErrors.TooLarge", "CertificateTemplateErrors.TooLarge"],
        [ErrorKind.Unavailable] = ["VideoErrors.ConversionUnconfigured", "VideoErrors.FileMissing", "VideoErrors.StorageUnconfigured"],
    };

    [Fact]
    public void Each_refusal_is_of_the_kind_its_page_expects()
    {
        var expected = Named.SelectMany(kind => kind.Value.Select(name => (Name: name, Kind: kind.Key))).ToDictionary(item => item.Name, item => item.Kind);
        var refusals = Refusals().ToDictionary(item => item.Name, item => item.Error.Kind);

        Assert.Empty(expected.Keys.Except(refusals.Keys));
        Assert.Empty(refusals.Where(item => item.Value != expected.GetValueOrDefault(item.Key, ErrorKind.Validation)).Select(item => $"{item.Key} is {item.Value}"));
    }

    [Fact]
    public void No_refusal_is_written_twice()
    {
        var twice = Refusals().GroupBy(item => (item.Error.Code, item.Error.Message)).Where(group => group.Count() > 1)
            .Select(group => string.Join(" = ", group.Select(item => item.Name).Order())).Order();

        // the same words, said of two different things
        Assert.Equal(["ActivityErrors.NotAllowed = CertificateErrors.NotAllowed", "LearningTrackErrors.CreatedAtRequired = LearningTrackRevisionErrors.CreatedAtRequired"], twice);
    }

    /// <summary>Every refusal of the catalogs of the module; one that names something is asked with a name of its own.</summary>
    private static IEnumerable<(string Name, DomainError Error)> Refusals() =>
        new[] { typeof(LearningErrors).Assembly, typeof(LearningTrack).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Name.EndsWith("Errors", StringComparison.Ordinal))
            .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public)
                .Where(method => method.ReturnType == typeof(DomainError))
                .Select(method => ($"{type.Name}.{method.Name.Replace("get_", string.Empty, StringComparison.Ordinal)}", Ask(method))));

    private static DomainError Ask(MethodInfo refusal) =>
        (DomainError)refusal.Invoke(null, refusal.GetParameters().Select(Sample).ToArray())!;

    private static object? Sample(ParameterInfo parameter) =>
        parameter.ParameterType == typeof(string) ? parameter.Name
            : parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType)
            : null;
}
