using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The category of a training becomes a key. Until now the server took the trainings out before deleting a category, and one
    /// put in it at that very moment stayed pointing at nothing: those come out here.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160000_AddCourseCategoryKey")]
    public partial class AddCourseCategoryKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE learning."PlatformCourses" AS course SET "CategoryId" = NULL
                WHERE course."CategoryId" IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM learning."CourseCategories" AS category WHERE category."Id" = course."CategoryId");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_PlatformCourses_CategoryId",
                schema: "learning",
                table: "PlatformCourses",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_PlatformCourses_CourseCategories_CategoryId",
                schema: "learning",
                table: "PlatformCourses",
                column: "CategoryId",
                principalSchema: "learning",
                principalTable: "CourseCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlatformCourses_CourseCategories_CategoryId",
                schema: "learning",
                table: "PlatformCourses");

            migrationBuilder.DropIndex(
                name: "IX_PlatformCourses_CategoryId",
                schema: "learning",
                table: "PlatformCourses");
        }
    }
}
