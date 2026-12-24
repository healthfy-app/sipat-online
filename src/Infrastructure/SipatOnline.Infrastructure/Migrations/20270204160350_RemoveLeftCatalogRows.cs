using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// Takes out what deleted videos and trainings left behind: whose they were, the assuntos and the plans they were in. From
    /// now on it goes with them.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160350_RemoveLeftCatalogRows")]
    public partial class RemoveLeftCatalogRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM tenancy."CompanyVideos" AS item WHERE NOT EXISTS (SELECT 1 FROM learning."PlatformCourseVideos" AS video WHERE video."Id" = item."VideoId");
                DELETE FROM learning."VideoSubjectLinks" AS item WHERE NOT EXISTS (SELECT 1 FROM learning."PlatformCourseVideos" AS video WHERE video."Id" = item."VideoId");
                DELETE FROM tenancy."CompanySubjects" AS item WHERE NOT EXISTS (SELECT 1 FROM learning."PlatformCourses" AS course WHERE course."Id" = item."CourseId");
                DELETE FROM tenancy."PlanSubjectExclusions" AS item WHERE NOT EXISTS (SELECT 1 FROM learning."PlatformCourses" AS course WHERE course."Id" = item."CourseId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // they were of nothing: there is nothing to bring back
        }
    }
}
