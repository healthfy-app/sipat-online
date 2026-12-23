using Microsoft.AspNetCore.Routing;
using SipatOnline.Learning.Endpoints.Activities;
using SipatOnline.Learning.Endpoints.Audiences;
using SipatOnline.Learning.Endpoints.Certificates;
using SipatOnline.Learning.Endpoints.Covers;
using SipatOnline.Learning.Endpoints.Distribution;
using SipatOnline.Learning.Endpoints.Draws;
using SipatOnline.Learning.Endpoints.Lessons;
using SipatOnline.Learning.Endpoints.Participation;
using SipatOnline.Learning.Endpoints.Programs;
using SipatOnline.Learning.Endpoints.Quality;
using SipatOnline.Learning.Endpoints.Reports;
using SipatOnline.Learning.Endpoints.Tracks;

namespace SipatOnline.Learning.Endpoints;

/// <summary>The routes of the Learning module. The host maps them with one call.</summary>
public static class LearningEndpoints
{
    public static IEndpointRouteBuilder MapLearningEndpoints(this IEndpointRouteBuilder endpoints) => endpoints
        .MapTrackEndpoints()
        .MapSipatPlanEndpoints()
        .MapTemplateDaysEndpoints()
        .MapTrainingAudienceEndpoints()
        .MapParticipationEndpoints()
        .MapCoverEndpoints()
        .MapActivityEndpoints()
        .MapLessonMediaEndpoints()
        .MapDistributionEndpoints()
        .MapLearningReportEndpoints()
        .MapParticipantOutcomeEndpoints()
        .MapPlaybackQualityEndpoints()
        .MapCertificateEndpoints()
        .MapCompanyCertificateEndpoints()
        .MapPlatformCertificateEndpoints()
        .MapCertificateTemplateEndpoints()
        .MapDrawEndpoints();
}
