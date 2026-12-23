using Microsoft.AspNetCore.Routing;
using SipatOnline.Learning.Endpoints.Activities;
using SipatOnline.Learning.Endpoints.Audiences;
using SipatOnline.Learning.Endpoints.Captions;
using SipatOnline.Learning.Endpoints.Catalog;
using SipatOnline.Learning.Endpoints.Categories;
using SipatOnline.Learning.Endpoints.Certificates;
using SipatOnline.Learning.Endpoints.CompanyGames;
using SipatOnline.Learning.Endpoints.CompanyTrainings;
using SipatOnline.Learning.Endpoints.CompanyVideos;
using SipatOnline.Learning.Endpoints.Covers;
using SipatOnline.Learning.Endpoints.Distribution;
using SipatOnline.Learning.Endpoints.Draws;
using SipatOnline.Learning.Endpoints.GameMetrics;
using SipatOnline.Learning.Endpoints.Games;
using SipatOnline.Learning.Endpoints.Lessons;
using SipatOnline.Learning.Endpoints.Participation;
using SipatOnline.Learning.Endpoints.PlanSubjects;
using SipatOnline.Learning.Endpoints.Programs;
using SipatOnline.Learning.Endpoints.Quality;
using SipatOnline.Learning.Endpoints.Ranking;
using SipatOnline.Learning.Endpoints.Reports;
using SipatOnline.Learning.Endpoints.SipatPrograms;
using SipatOnline.Learning.Endpoints.Subjects;
using SipatOnline.Learning.Endpoints.Tracks;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints;

/// <summary>The routes of the Learning module. The host maps them with one call.</summary>
public static class LearningEndpoints
{
    public static IEndpointRouteBuilder MapLearningEndpoints(this IEndpointRouteBuilder endpoints) => endpoints
        .MapCourseEndpoints()
        .MapCourseCoverEndpoints()
        .MapCompanyCatalogEndpoints()
        .MapPlanSubjectEndpoints()
        .MapSipatProgramEndpoints()
        .MapGameLibraryEndpoints()
        .MapGamePlacementEndpoints()
        .MapRankingEndpoints()
        .MapGameMetricEndpoints()
        .MapCompanyTrainingEndpoints()
        .MapCompanyGameEndpoints()
        .MapSubjectEndpoints()
        .MapCategoryEndpoints()
        .MapGameExtrasEndpoints()
        .MapVideoLibraryEndpoints()
        .MapVideoUploadEndpoints()
        .MapVideoDetailsEndpoints()
        .MapVideoCaptionEndpoints()
        .MapCaptionQueueEndpoints()
        .MapVideoCompanyEndpoints()
        .MapCompanyVideoEndpoints()
        .MapCompanyUploadEndpoints()
        .MapUsableVideoEndpoints()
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
